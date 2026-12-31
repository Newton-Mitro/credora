using System.Data;
using System.Globalization;
using Credora.Api;
using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Loans;
using Credora.Domain.Shares;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/branches/teller-cash-transactions")]
public sealed class DepositCashTransactionsController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    private const decimal MaximumAmount = 99999999999999.9999m;

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.TellerCashTransactionsAccess)]
    public async Task<ActionResult<PagedResponse<DepositCashTransactionResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken,
        [FromQuery] bool includeAllBranches = false)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);
        if (!OrganizationBranchAssignment.TryResolveFilter(
                branchId, includeAllBranches, actor.AssignedBranchId, User, out var effectiveBranchId))
        {
            return Forbid();
        }

        var query = TransactionQuery();
        if (effectiveBranchId.HasValue)
        {
            query = query.Where(x => x.TellerSession!.BranchBusinessDay!.BranchId == effectiveBranchId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var transactions = await query
            .OrderByDescending(x => x.RecordedAt)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        var userDisplayNames = await UserDisplayNameResolver.LoadAsync(
            db,
            transactions.SelectMany(x => new Guid?[] { x.TellerSession!.TellerUserId, x.RecordedById }),
            cancellationToken);
        return Ok(new PagedResponse<DepositCashTransactionResponse>(
            transactions.Select(transaction => ToResponse(transaction, userDisplayNames)).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.TellerCashTransactionsRecordAccess)]
    public async Task<ActionResult<DepositCashTransactionResponse>> Create(
        CreateDepositCashTransactionRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.TellerSessionId == Guid.Empty ||
            request.DepositAccountId == Guid.Empty ||
            request.IdempotencyKey == Guid.Empty ||
            !Enum.IsDefined(request.Type) ||
            !TryParseAmount(request.Amount, out var amount) ||
            amount <= 0 ||
            request.Notes?.Trim().Length is > 500)
        {
            return BadRequest("Choose a teller session and active deposit account, enter a positive amount with at most four decimal places, and provide notes of at most 500 characters.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var existing = await TransactionQuery()
                .SingleOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
            if (existing is not null)
            {
                if (existing.RecordedById == actor.UserId.Value &&
                    existing.TellerSessionId == request.TellerSessionId &&
                    existing.DepositAccountId == request.DepositAccountId &&
                    existing.Type == request.Type &&
                    existing.Amount == amount &&
                    existing.Notes == NormalizeOptional(request.Notes))
                {
                    return Ok(await ToResponseAsync(existing, cancellationToken));
                }
                return Conflict("This transaction request key has already been used.");
            }

            var session = await db.TellerSessions
                .Include(x => x.BranchBusinessDay)
                .ThenInclude(x => x!.Branch)
                .SingleOrDefaultAsync(x => x.Id == request.TellerSessionId, cancellationToken);
            if (session is null) return NotFound("The teller session was not found in this organization.");
            if (session.TellerUserId != actor.UserId.Value) return Forbid();
            if (session.IsClosed || session.BranchBusinessDay?.IsClosed != false ||
                session.BranchBusinessDay.Branch?.IsActive != true)
            {
                return Conflict("Cash transactions can only be recorded in an open teller session and branch business day.");
            }

            var account = await db.DepositAccounts
                .Include(x => x.Customer)
                .Include(x => x.Product)
                .Include(x => x.PolicyVersion)
                .SingleOrDefaultAsync(x => x.Id == request.DepositAccountId, cancellationToken);
            if (account is null) return NotFound("The deposit account was not found in this organization.");
            if (account.Status != DepositAccountStatus.Active ||
                account.Customer.Status != CustomerStatus.Verified ||
                !account.Product.IsActive)
            {
                return Conflict("Only active deposit accounts for verified customers and active products can be used.");
            }
            if (account.PolicyVersion.Type is not (DepositProductType.Savings or DepositProductType.SpecialDeposit))
            {
                return Conflict("Cash deposits and withdrawals are currently supported only for savings and special-deposit accounts.");
            }
            if (!string.Equals(account.CurrencyCode, session.CurrencyCode, StringComparison.Ordinal))
            {
                return Conflict("The deposit account and teller session currencies must match.");
            }
            if (!session.BranchBusinessDay.Branch.CashAccountId.HasValue ||
                !account.Product.DepositLiabilityAccountId.HasValue)
            {
                return Conflict("Configure an eligible cash asset account for the branch and a deposit liability account for the product before recording transactions.");
            }

            var currentBalance = await GetAccountBalanceAsync(account.Id, account.OpeningBalance, cancellationToken);
            var pendingDeposits = await GetPendingAmountAsync(
                account.Id,
                DepositCashTransactionType.Deposit,
                cancellationToken);
            var pendingWithdrawals = await GetPendingAmountAsync(
                account.Id,
                DepositCashTransactionType.Withdrawal,
                cancellationToken);
            var collateralHold = await GetActiveCollateralHoldAsync(account.Id, cancellationToken);
            if (request.Type == DepositCashTransactionType.Deposit)
            {
                if (account.PolicyVersion.MaximumBalance is decimal maximum &&
                    currentBalance + pendingDeposits + amount > maximum)
                {
                    return Conflict("The transaction would exceed the account's maximum balance.");
                }
            }
            else
            {
                var minimum = account.PolicyVersion.MinimumBalance ?? 0m;
                if (currentBalance - pendingWithdrawals - amount < minimum + collateralHold)
                {
                    return Conflict("The withdrawal would breach the account's minimum balance or active collateral hold.");
                }

                var availableCash = await GetExpectedCashAsync(session.Id, session.OpeningCash, cancellationToken);
                var reservedWithdrawals = await GetPendingWithdrawalCashAsync(session.Id, cancellationToken);
                var reservedTransfers = await db.TellerCashTransfers
                    .Where(x => x.FromTellerSessionId == session.Id &&
                                x.Status == TellerCashTransferStatus.Pending)
                    .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
                var reservedLoanDisbursements = await db.LoanApplicationDisbursementRequests
                    .Where(x => x.TellerSessionId == session.Id &&
                                x.Status == LoanDisbursementRequestStatus.Pending)
                    .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
                if (availableCash - reservedWithdrawals - reservedTransfers - reservedLoanDisbursements < amount)
                {
                    return Conflict("The withdrawal exceeds the teller's available cash.");
                }
            }

            var cashAccountId = session.BranchBusinessDay.Branch.CashAccountId.Value;
            var liabilityAccountId = account.Product.DepositLiabilityAccountId.Value;
            var eligibleAccounts = await db.ChartOfAccounts.CountAsync(
                x => (x.Id == cashAccountId && x.AccountType == ChartAccountType.Asset ||
                      x.Id == liabilityAccountId && x.AccountType == ChartAccountType.Liability) &&
                     x.IsActive &&
                     x.AllowDirectPosting,
                cancellationToken);
            if (eligibleAccounts != 2)
            {
                return Conflict("The branch cash and product liability accounts must remain active, posting-enabled accounts of the correct type.");
            }

            var transactionRecord = new DepositCashTransaction
            {
                OrganizationId = organization.OrganizationId.Value,
                DepositAccountId = account.Id,
                TellerSessionId = session.Id,
                CashAccountId = cashAccountId,
                DepositLiabilityAccountId = liabilityAccountId,
                IdempotencyKey = request.IdempotencyKey,
                Amount = amount,
                Type = request.Type,
                Reference = $"DCT-{Guid.NewGuid():N}".ToUpperInvariant(),
                Notes = NormalizeOptional(request.Notes),
                RecordedAt = DateTimeOffset.UtcNow,
                RecordedById = actor.UserId.Value,
                DepositAccount = account,
                TellerSession = session
            };
            db.DepositCashTransactions.Add(transactionRecord);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(transactionRecord, cancellationToken));
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The deposit account or teller cash balance changed concurrently. Refresh and try again.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_deposit_cash_transactions_OrganizationId_IdempotencyKey"
            })
        {
            return Conflict("This transaction request key has already been used.");
        }
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PermissionCodes.TellerCashTransactionsApproveAccess)]
    public async Task<ActionResult<DepositCashTransactionResponse>> Approve(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var cashTransaction = await TransactionQuery()
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (cashTransaction is null) return NotFound();
            if (cashTransaction.Status == DepositCashTransactionStatus.Posted &&
                cashTransaction.ResolvedById == actor.UserId.Value)
            {
                return Ok(await ToResponseAsync(cashTransaction, cancellationToken));
            }
            if (cashTransaction.Status != DepositCashTransactionStatus.PendingApproval)
            {
                return Conflict("Only a pending deposit cash transaction can be approved.");
            }
            if (cashTransaction.RecordedById == actor.UserId.Value)
            {
                return Conflict("The staff member who recorded the transaction cannot approve it.");
            }

            var session = cashTransaction.TellerSession!;
            var account = cashTransaction.DepositAccount!;
            var businessDay = session.BranchBusinessDay!;
            if (session.IsClosed || businessDay.IsClosed || !businessDay.Branch!.IsActive)
            {
                return Conflict("The teller session and branch business day must remain open to approve this transaction.");
            }
            if (account.Status != DepositAccountStatus.Active ||
                account.Customer.Status != CustomerStatus.Verified ||
                !account.Product.IsActive ||
                account.PolicyVersion.Type is not (DepositProductType.Savings or DepositProductType.SpecialDeposit))
            {
                return Conflict("The deposit account, customer, and product must remain eligible to approve the transaction.");
            }
            var hasOpenPeriod = await db.AccountingPeriods.AnyAsync(
                x => !x.IsClosed &&
                     x.StartDate <= businessDay.BusinessDate &&
                     x.EndDate >= businessDay.BusinessDate,
                cancellationToken);
            if (!hasOpenPeriod)
            {
                return Conflict("The business date must fall within an open accounting period.");
            }

            var currentBalance = await GetAccountBalanceAsync(account.Id, account.OpeningBalance, cancellationToken);
            var pendingAmount = await GetPendingAmountAsync(
                account.Id,
                cashTransaction.Type,
                cancellationToken,
                cashTransaction.Id);
            var collateralHold = cashTransaction.Type == DepositCashTransactionType.Withdrawal
                ? await GetActiveCollateralHoldAsync(account.Id, cancellationToken)
                : 0m;
            if (cashTransaction.Type == DepositCashTransactionType.Deposit &&
                account.PolicyVersion.MaximumBalance is decimal maximum &&
                currentBalance + pendingAmount + cashTransaction.Amount > maximum)
            {
                return Conflict("The approved deposit would exceed the account's maximum balance.");
            }
            if (cashTransaction.Type == DepositCashTransactionType.Withdrawal)
            {
                var minimum = account.PolicyVersion.MinimumBalance ?? 0m;
                if (currentBalance - pendingAmount - cashTransaction.Amount < minimum + collateralHold)
                {
                    return Conflict("The approved withdrawal would breach the account's minimum balance or active collateral hold.");
                }
                var expectedCash = await GetExpectedCashAsync(session.Id, session.OpeningCash, cancellationToken);
                var reservedWithdrawals = await GetPendingWithdrawalCashAsync(
                    session.Id,
                    cancellationToken,
                    cashTransaction.Id);
                var reservedTransfers = await db.TellerCashTransfers
                    .Where(x => x.FromTellerSessionId == session.Id &&
                                x.Status == TellerCashTransferStatus.Pending)
                    .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
                var reservedLoanDisbursements = await db.LoanApplicationDisbursementRequests
                    .Where(x => x.TellerSessionId == session.Id &&
                                x.Status == LoanDisbursementRequestStatus.Pending)
                    .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
                if (expectedCash - reservedWithdrawals - reservedTransfers -
                    reservedLoanDisbursements < cashTransaction.Amount)
                {
                    return Conflict("The approved withdrawal exceeds the teller's available cash.");
                }
            }

            var eligibleAccounts = await db.ChartOfAccounts.CountAsync(
                x => (x.Id == cashTransaction.CashAccountId && x.AccountType == ChartAccountType.Asset ||
                      x.Id == cashTransaction.DepositLiabilityAccountId && x.AccountType == ChartAccountType.Liability) &&
                     x.IsActive &&
                     x.AllowDirectPosting,
                cancellationToken);
            if (eligibleAccounts != 2)
            {
                return Conflict("The transaction's cash and deposit accounts must remain active, posting-enabled accounts of the correct type.");
            }

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var description = cashTransaction.Type == DepositCashTransactionType.Deposit
                ? $"Cash deposit to {account.AccountReference}"
                : $"Cash withdrawal from {account.AccountReference}";
            var cashSide = cashTransaction.Type == DepositCashTransactionType.Deposit
                ? JournalEntrySide.Debit
                : JournalEntrySide.Credit;
            var liabilitySide = cashSide == JournalEntrySide.Debit
                ? JournalEntrySide.Credit
                : JournalEntrySide.Debit;
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = cashTransaction.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = cashTransaction.CashAccountId,
                    Side = cashSide,
                    Amount = cashTransaction.Amount,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = cashTransaction.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = cashTransaction.DepositLiabilityAccountId,
                    Side = liabilitySide,
                    Amount = cashTransaction.Amount,
                    Description = description
                }
            };
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = cashTransaction.OrganizationId,
                BranchId = businessDay.BranchId,
                TransactionDate = businessDay.BusinessDate,
                Description = description,
                Reference = cashTransaction.Reference,
                CurrencyCode = account.CurrencyCode,
                Status = JournalVoucherStatus.Posted,
                CreatedById = cashTransaction.RecordedById,
                Lines = lines
            };
            var posting = new JournalPosting
            {
                Id = postingId,
                OrganizationId = cashTransaction.OrganizationId,
                BranchId = businessDay.BranchId,
                JournalVoucherId = voucherId,
                PostingDate = businessDay.BusinessDate,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = Guid.NewGuid(),
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = cashTransaction.OrganizationId,
                    BranchId = businessDay.BranchId,
                    JournalPostingId = postingId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };
            voucher.Posting = posting;
            db.JournalVouchers.Add(voucher);
            cashTransaction.Approve(actor.UserId.Value, DateTimeOffset.UtcNow, posting.Id);
            cashTransaction.JournalPosting = posting;
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            cashTransaction.DepositAccount = account;
            cashTransaction.TellerSession = session;
            return Ok(await ToResponseAsync(cashTransaction, cancellationToken));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The transaction was resolved by another staff member. Reload the list.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_deposit_cash_transactions_OrganizationId_JournalPostingId"
            })
        {
            return Conflict("A journal posting already exists for this deposit transaction.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The account or teller balance changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PermissionCodes.TellerCashTransactionsApproveAccess)]
    public async Task<ActionResult<DepositCashTransactionResponse>> Reject(
        Guid id,
        RejectDepositCashTransactionRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
        {
            return BadRequest("A rejection reason is required and must be at most 500 characters.");
        }

        var cashTransaction = await TransactionQuery()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (cashTransaction is null) return NotFound();
        try
        {
            cashTransaction.Reject(actor.UserId.Value, DateTimeOffset.UtcNow, request.Reason);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The transaction was resolved by another staff member. Reload the list.");
        }
        return Ok(await ToResponseAsync(cashTransaction, cancellationToken));
    }

    private IQueryable<DepositCashTransaction> TransactionQuery() =>
        db.DepositCashTransactions
            .Include(x => x.DepositAccount)
            .ThenInclude(x => x!.Customer)
            .Include(x => x.DepositAccount)
            .ThenInclude(x => x!.Product)
            .Include(x => x.DepositAccount)
            .ThenInclude(x => x!.PolicyVersion)
            .Include(x => x.TellerSession)
            .ThenInclude(x => x!.BranchBusinessDay)
            .ThenInclude(x => x!.Branch);

    private async Task<decimal> GetAccountBalanceAsync(
        Guid accountId,
        decimal openingBalance,
        CancellationToken cancellationToken)
    {
        var deposits = await db.DepositCashTransactions
            .Where(x => x.DepositAccountId == accountId &&
                        x.Status == DepositCashTransactionStatus.Posted &&
                        x.Type == DepositCashTransactionType.Deposit)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var withdrawals = await db.DepositCashTransactions
            .Where(x => x.DepositAccountId == accountId &&
                        x.Status == DepositCashTransactionStatus.Posted &&
                        x.Type == DepositCashTransactionType.Withdrawal)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        return openingBalance + deposits - withdrawals;
    }

    private async Task<decimal> GetPendingAmountAsync(
        Guid accountId,
        DepositCashTransactionType type,
        CancellationToken cancellationToken,
        Guid? exceptTransactionId = null)
    {
        return await db.DepositCashTransactions
            .Where(x => x.DepositAccountId == accountId &&
                        x.Type == type &&
                        x.Status == DepositCashTransactionStatus.PendingApproval &&
                        (!exceptTransactionId.HasValue || x.Id != exceptTransactionId.Value))
            .SumAsync(x => (decimal?)x.Amount, cancellationToken)
            ?? 0m;
    }

    private async Task<decimal> GetActiveCollateralHoldAsync(
        Guid depositAccountId,
        CancellationToken cancellationToken) =>
        await db.LoanApplicationCollateral
            .Where(x => x.DepositAccountId == depositAccountId && x.ReleasedAt == null)
            .SumAsync(x => (decimal?)x.PledgedAmount, cancellationToken)
            ?? 0m;

    private async Task<decimal> GetExpectedCashAsync(
        Guid sessionId,
        decimal openingCash,
        CancellationToken cancellationToken)
    {
        var incoming = await db.TellerCashTransfers
            .Where(x => x.ToTellerSessionId == sessionId && x.Status == TellerCashTransferStatus.Accepted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var outgoing = await db.TellerCashTransfers
            .Where(x => x.FromTellerSessionId == sessionId && x.Status == TellerCashTransferStatus.Accepted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var deposits = await db.DepositCashTransactions
            .Where(x => x.TellerSessionId == sessionId &&
                        x.Status == DepositCashTransactionStatus.Posted &&
                        x.Type == DepositCashTransactionType.Deposit)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var withdrawals = await db.DepositCashTransactions
            .Where(x => x.TellerSessionId == sessionId &&
                        x.Status == DepositCashTransactionStatus.Posted &&
                        x.Type == DepositCashTransactionType.Withdrawal)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var loanDisbursements = await db.LoanApplicationDisbursementRequests
            .Where(x => x.TellerSessionId == sessionId &&
                        x.Channel == LoanDisbursementChannel.TellerCash &&
                        x.Status == LoanDisbursementRequestStatus.Posted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var sharePurchases = await db.SharePurchaseTransactions
            .Where(x => x.TellerSessionId == sessionId && x.Status == SharePurchaseStatus.Posted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        return openingCash + incoming - outgoing + deposits - withdrawals -
            loanDisbursements + sharePurchases;
    }

    private async Task<decimal> GetPendingWithdrawalCashAsync(
        Guid sessionId,
        CancellationToken cancellationToken,
        Guid? exceptTransactionId = null)
    {
        return await db.DepositCashTransactions
            .Where(x => x.TellerSessionId == sessionId &&
                        x.Type == DepositCashTransactionType.Withdrawal &&
                        x.Status == DepositCashTransactionStatus.PendingApproval &&
                        (!exceptTransactionId.HasValue || x.Id != exceptTransactionId.Value))
            .SumAsync(x => (decimal?)x.Amount, cancellationToken)
            ?? 0m;
    }

    private async Task<IDbContextTransaction?> BeginSerializableTransactionAsync(CancellationToken cancellationToken) =>
        db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

    private static bool IsSerializationFailure(Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } ||
        exception is DbUpdateException
        {
            InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
        };

    private static bool TryParseAmount(string? value, out decimal amount)
    {
        amount = 0;
        return !string.IsNullOrWhiteSpace(value) &&
            decimal.TryParse(
                value.Trim(),
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out amount) &&
            amount > 0 &&
            amount <= MaximumAmount &&
            decimal.Round(amount, 4) == amount;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.####", CultureInfo.InvariantCulture);

    private async Task<DepositCashTransactionResponse> ToResponseAsync(
        DepositCashTransaction transaction,
        CancellationToken cancellationToken)
    {
        var userDisplayNames = await UserDisplayNameResolver.LoadAsync(
            db,
            new Guid?[] { transaction.TellerSession!.TellerUserId, transaction.RecordedById },
            cancellationToken);
        return ToResponse(transaction, userDisplayNames);
    }

    private static DepositCashTransactionResponse ToResponse(
        DepositCashTransaction transaction,
        IReadOnlyDictionary<Guid, string> userDisplayNames)
    {
        var account = transaction.DepositAccount!;
        var customer = account.Customer;
        var customerName = customer.CustomerType == CustomerType.Organization
            ? customer.OrganizationName ?? string.Empty
            : string.Join(' ', new[] { customer.FirstName, customer.LastName }
                .Where(x => !string.IsNullOrWhiteSpace(x)));
        var businessDay = transaction.TellerSession!.BranchBusinessDay!;
        var branch = businessDay.Branch!;
        return new DepositCashTransactionResponse(
            transaction.Id,
            transaction.TellerSessionId,
            transaction.TellerSession!.TellerUserId,
            branch.Id,
            branch.Code,
            branch.Name,
            businessDay.BusinessDate,
            account.Id,
            account.AccountReference,
            customerName,
            account.Product.Name,
            account.CurrencyCode,
            transaction.Type,
            FormatAmount(transaction.Amount),
            transaction.Status,
            transaction.Reference,
            transaction.Notes,
            transaction.RecordedAt,
            transaction.RecordedById,
            transaction.ResolvedAt,
            transaction.ResolvedById,
            transaction.RejectionReason,
            transaction.JournalPostingId,
            userDisplayNames.GetValueOrDefault(transaction.TellerSession!.TellerUserId),
            userDisplayNames.GetValueOrDefault(transaction.RecordedById));
    }
}
