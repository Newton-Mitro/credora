using Credora.Api;
using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Payments;
using Credora.Domain.Accounting;
using Credora.Domain.Deposits;
using Credora.Domain.Organizations;
using System.Security.Cryptography;
using System.Text;
using Npgsql;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/payments")]
public sealed class PaymentsController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor,
    IConfiguration configuration) : ControllerBase
{
    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.PaymentsAccess)]
    public async Task<ActionResult<PagedResponse<PaymentTransactionResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.PaymentTransactions.AsQueryable();
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.RequestedAt)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        return Ok(new PagedResponse<PaymentTransactionResponse>(
            await ToResponsesAsync(items, cancellationToken),
            pagination.Page,
            pagination.PageSize,
            total));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.PaymentsRecord)]
    public async Task<ActionResult<PaymentTransactionResponse>> Create(
        CreatePaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty ||
            request.CurrencyCode.Trim().Length != 3 ||
            string.IsNullOrWhiteSpace(request.CurrencyCode) ||
            !Enum.IsDefined(request.Method) ||
            !TryParseAmount(request.Amount, out var amount) ||
            amount <= 0)
        {
            return BadRequest("Enter a positive amount with at most four decimal places and a three-letter currency code.");
        }

        var existing = await db.PaymentTransactions
            .SingleOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            if (existing.RequestedById == actor.UserId.Value &&
                existing.Method == request.Method &&
                existing.Amount == amount &&
                existing.CurrencyCode == request.CurrencyCode.Trim().ToUpperInvariant())
                return Ok(await ToResponseAsync(existing, cancellationToken));
            return Conflict("This payment request key has already been used.");
        }

        var payment = new PaymentTransaction
        {
            OrganizationId = organization.OrganizationId.Value,
            IdempotencyKey = request.IdempotencyKey,
            CustomerId = request.CustomerId,
            DepositAccountId = request.DepositAccountId,
            Method = request.Method,
            Amount = amount,
            CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant(),
            Reference = $"PAY-{Guid.NewGuid():N}".ToUpperInvariant(),
            ProviderName = NormalizeOptional(request.ProviderName),
            ProviderReference = NormalizeOptional(request.ProviderReference),
            CallbackKey = Guid.NewGuid().ToString("N"),
            Status = PaymentTransactionStatus.Pending,
            RequestedAt = DateTimeOffset.UtcNow,
            RequestedById = actor.UserId.Value,
            Notes = NormalizeOptional(request.Notes)
        };
        db.PaymentTransactions.Add(payment);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict("The payment could not be created. Retry with the same idempotency key or inspect the provider reference.");
        }
        return Ok(await ToResponseAsync(payment, cancellationToken));
    }

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Policy = PermissionCodes.PaymentsConfirm)]
    public async Task<ActionResult<PaymentTransactionResponse>> Confirm(
        Guid id,
        ResolvePaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        var payment = await db.PaymentTransactions.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (payment is null) return NotFound();
        if (payment.Status != PaymentTransactionStatus.Pending)
            return Conflict("Only a pending payment can be confirmed.");
        if (payment.RequestedById == actor.UserId.Value)
            return Conflict("The staff member who recorded the payment cannot confirm it.");

        payment.Status = PaymentTransactionStatus.Confirmed;
        payment.ResolvedAt = DateTimeOffset.UtcNow;
        payment.ResolvedById = actor.UserId.Value;
        payment.Notes = NormalizeOptional(request.Notes) ?? payment.Notes;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await ToResponseAsync(payment, cancellationToken));
    }

    [HttpPost("{id:guid}/settlement-reversal")]
    [Authorize(Policy = PermissionCodes.PaymentsConfirm)]
    public async Task<ActionResult<PaymentTransactionResponse>> ReverseSettlement(
        Guid id,
        RefundPaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty ||
            !TryParseAmount(request.Amount, out var reversalAmount) ||
            reversalAmount <= 0)
        {
            return BadRequest("Enter a positive reversal amount with at most four decimal places.");
        }

        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken)
            : null;
        try
        {
            var payment = await db.PaymentTransactions
                .Include(x => x.DepositAccount)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (payment is null) return NotFound();
            if (!payment.SettlementJournalPostingId.HasValue ||
                !payment.SettlementFundingAccountId.HasValue ||
                !payment.DepositLiabilityAccountId.HasValue)
            {
                return Conflict("The payment has no settled journal posting to reverse.");
            }
            if (payment.RequestedById == actor.UserId.Value)
            {
                return Conflict("The staff member who recorded the payment cannot reverse its settlement.");
            }
            if (payment.RefundReversalJournalPostingId.HasValue)
            {
                if (payment.ReversalIdempotencyKey == request.IdempotencyKey)
                    return Ok(await ToResponseAsync(payment, cancellationToken));
                return Conflict("This settlement already has a different reversal key.");
            }
            if (reversalAmount != payment.Amount)
            {
                return Conflict("The settlement reversal must equal the full settled amount.");
            }
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (!await db.AccountingPeriods.AnyAsync(
                    period => !period.IsClosed &&
                              period.StartDate <= today &&
                              period.EndDate >= today,
                    cancellationToken))
            {
                return Conflict("The reversal date must fall within an open accounting period.");
            }
            var originalPosting = await db.JournalPostings
                .Include(x => x.Entries)
                .SingleOrDefaultAsync(
                    x => x.Id == payment.SettlementJournalPostingId.Value &&
                         x.OrganizationId == payment.OrganizationId,
                    cancellationToken);
            if (originalPosting is null)
            {
                return Conflict("The original settlement posting was not found.");
            }
            if (await db.JournalVouchers.AnyAsync(
                    x => x.ReversalOfPostingId == originalPosting.Id,
                    cancellationToken))
            {
                return Conflict("A reversal has already been requested for this settlement.");
            }

            var voucherId = Guid.NewGuid();
            var reversalPostingId = Guid.NewGuid();
            var description = $"Settlement reversal for payment {payment.Reference}";
            var lines = originalPosting.Entries
                .Select(entry => new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = payment.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = entry.ChartOfAccountId,
                    Side = entry.Side == JournalEntrySide.Debit
                        ? JournalEntrySide.Credit
                        : JournalEntrySide.Debit,
                    Amount = reversalAmount,
                    Description = description
                })
                .ToList();
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = payment.OrganizationId,
                BranchId = originalPosting.BranchId,
                TransactionDate = today,
                Description = description,
                Reference = payment.Reference,
                CurrencyCode = payment.CurrencyCode,
                Status = JournalVoucherStatus.Posted,
                ReversalOfPostingId = originalPosting.Id,
                ReversalReason = NormalizeOptional(request.Notes) ?? "Settlement reversed.",
                CreatedById = actor.UserId.Value,
                Lines = lines
            };
            var reversalPosting = new JournalPosting
            {
                Id = reversalPostingId,
                OrganizationId = payment.OrganizationId,
                BranchId = originalPosting.BranchId,
                JournalVoucherId = voucherId,
                PostingDate = today,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = request.IdempotencyKey,
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = payment.OrganizationId,
                    BranchId = originalPosting.BranchId,
                    JournalPostingId = reversalPostingId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };
            voucher.Posting = reversalPosting;
            payment.RefundReversalJournalPostingId = reversalPostingId;
            payment.ReversalIdempotencyKey = request.IdempotencyKey;
            payment.RefundedAmount = payment.Amount;
            payment.RefundProcessedAt = reversalPosting.PostedAt;
            payment.RefundProcessedById = actor.UserId.Value;
            payment.Status = PaymentTransactionStatus.Reversed;
            payment.IsReconciled = false;
            payment.ReconciliationReference = null;
            db.JournalVouchers.Add(voucher);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(payment, cancellationToken));
        }
        catch (DbUpdateException)
        {
            return Conflict("The settlement reversal could not be posted. Retry with the same idempotency key.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The settlement changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PermissionCodes.PaymentsConfirm)]
    public async Task<ActionResult<PaymentTransactionResponse>> Reject(
        Guid id,
        RejectPaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
            return BadRequest("A rejection reason is required and must be at most 500 characters.");

        var payment = await db.PaymentTransactions.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (payment is null) return NotFound();
        if (payment.Status != PaymentTransactionStatus.Pending)
            return Conflict("Only a pending payment can be rejected.");
        if (payment.RequestedById == actor.UserId.Value)
            return Conflict("The staff member who recorded the payment cannot reject it.");

        payment.Status = PaymentTransactionStatus.Rejected;
        payment.ResolvedAt = DateTimeOffset.UtcNow;
        payment.ResolvedById = actor.UserId.Value;
        payment.RejectionReason = request.Reason.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await ToResponseAsync(payment, cancellationToken));
    }

    [HttpPost("{id:guid}/reconcile")]
    [Authorize(Policy = PermissionCodes.PaymentsReconcile)]
    public async Task<ActionResult<PaymentTransactionResponse>> Reconcile(
        Guid id,
        ReconcilePaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.ReconciliationReference) ||
            request.ReconciliationReference.Trim().Length > 200)
            return BadRequest("A reconciliation reference is required and must be at most 200 characters.");

        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken)
            : null;
        try
        {
            var payment = await db.PaymentTransactions
                .Include(x => x.DepositAccount)
                    .ThenInclude(account => account!.Product)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (payment is null) return NotFound();
            if (payment.Status != PaymentTransactionStatus.Confirmed)
                return Conflict("Only a confirmed payment can be reconciled.");
            if (payment.IsReconciled)
            {
                if (payment.ReconciledById == actor.UserId.Value &&
                    payment.ReconciliationReference == request.ReconciliationReference.Trim())
                    return Ok(await ToResponseAsync(payment, cancellationToken));
                return Conflict("This payment is already reconciled with a different reference.");
            }
            if (!payment.DepositAccountId.HasValue ||
                payment.DepositAccount is null)
            {
                return Conflict("A deposit account is required before settlement posting.");
            }
            if (!payment.DepositAccount.Product.DepositLiabilityAccountId.HasValue)
            {
                return Conflict("The deposit product must configure a deposit liability account.");
            }
            var fundingAccountId = request.SettlementFundingAccountId;
            if (payment.Method == PaymentMethod.Cash)
            {
                if (payment.DepositAccount.BranchId.HasValue)
                {
                    var branch = await db.Branches
                        .SingleOrDefaultAsync(x => x.Id == payment.DepositAccount.BranchId.Value,
                            cancellationToken);
                    fundingAccountId = branch?.CashAccountId;
                }
            }
            if (!fundingAccountId.HasValue)
            {
                return Conflict("A settlement funding account is required.");
            }
            var liabilityAccountId = payment.DepositAccount.Product.DepositLiabilityAccountId.Value;
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (!await db.AccountingPeriods.AnyAsync(
                    period => !period.IsClosed &&
                              period.StartDate <= today &&
                              period.EndDate >= today,
                    cancellationToken))
            {
                return Conflict("The settlement date must fall within an open accounting period.");
            }
            var eligibleAccountCount = await db.ChartOfAccounts.CountAsync(
                account =>
                    (account.Id == fundingAccountId.Value ||
                     account.Id == liabilityAccountId) &&
                    account.IsActive &&
                    account.AllowDirectPosting,
                cancellationToken);
            if (eligibleAccountCount != 2)
            {
                return Conflict("The settlement funding and deposit liability accounts must be active and posting-enabled.");
            }
            var fundingAccount = await db.ChartOfAccounts
                .SingleAsync(x => x.Id == fundingAccountId.Value, cancellationToken);
            var liabilityAccount = await db.ChartOfAccounts
                .SingleAsync(x => x.Id == liabilityAccountId, cancellationToken);
            if (fundingAccount.AccountType != ChartAccountType.Asset ||
                liabilityAccount.AccountType != ChartAccountType.Liability)
            {
                return Conflict("Settlement funding must be an asset and deposit credit must be a liability.");
            }

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var description = $"Payment settlement {payment.Reference}";
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = payment.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = fundingAccountId.Value,
                    Side = JournalEntrySide.Debit,
                    Amount = payment.Amount,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = payment.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = liabilityAccountId,
                    Side = JournalEntrySide.Credit,
                    Amount = payment.Amount,
                    Description = description
                }
            };
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = payment.OrganizationId,
                BranchId = payment.DepositAccount.BranchId,
                TransactionDate = today,
                Description = description,
                Reference = payment.Reference,
                CurrencyCode = payment.CurrencyCode,
                Status = JournalVoucherStatus.Posted,
                CreatedById = actor.UserId.Value,
                Lines = lines
            };
            var posting = new JournalPosting
            {
                Id = postingId,
                OrganizationId = payment.OrganizationId,
                BranchId = payment.DepositAccount.BranchId,
                JournalVoucherId = voucherId,
                PostingDate = today,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = payment.IdempotencyKey,
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = payment.OrganizationId,
                    BranchId = payment.DepositAccount.BranchId,
                    JournalPostingId = postingId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };
            voucher.Posting = posting;
            payment.SettlementFundingAccountId = fundingAccountId;
            payment.DepositLiabilityAccountId = liabilityAccountId;
            payment.SettlementJournalPostingId = postingId;
            payment.IsReconciled = true;
            payment.ReconciledAt = posting.PostedAt;
            payment.ReconciledById = actor.UserId.Value;
            payment.ReconciliationReference = request.ReconciliationReference.Trim();
            db.JournalVouchers.Add(voucher);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(payment, cancellationToken));
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            return Conflict("The payment changed while settlement was being posted.");
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            return Conflict("The settlement journal could not be posted. Retry with the same reconciliation reference.");
        }
    }

    [HttpPost("/api/v1/payment-callbacks/{callbackKey}")]
    [AllowAnonymous]
    public async Task<ActionResult<PaymentTransactionResponse>> ReceiveCallback(
        string callbackKey,
        PaymentCallbackRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(callbackKey) ||
            string.IsNullOrWhiteSpace(request.ProviderReference) ||
            request.ProviderReference.Trim().Length > 200 ||
            string.IsNullOrWhiteSpace(request.PayloadHash) ||
            request.PayloadHash.Trim().Length != 64 ||
            !Enum.IsDefined(request.Status))
        {
            return BadRequest("A callback key, provider reference, 64-character payload hash, and status are required.");
        }
        var webhookSecret = configuration["Payments:WebhookSigningSecret"];
        if (!string.IsNullOrWhiteSpace(webhookSecret))
        {
            var signature = Request.Headers["X-Credora-Signature"].ToString();
            var canonicalPayload =
                $"{callbackKey}|{request.ProviderReference.Trim()}|{(int)request.Status}|{request.PayloadHash.Trim().ToLowerInvariant()}";
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(webhookSecret));
            var expectedSignature = Convert.ToHexString(
                hmac.ComputeHash(Encoding.UTF8.GetBytes(canonicalPayload))).ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(signature) ||
                !CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(signature.Trim().ToLowerInvariant()),
                    Encoding.UTF8.GetBytes(expectedSignature)))
            {
                return Unauthorized("The payment callback signature is invalid.");
            }
        }
        var payment = await db.PaymentTransactions
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.CallbackKey == callbackKey, cancellationToken);
        if (payment is null) return NotFound();
        if (!string.Equals(
                payment.ProviderReference,
                request.ProviderReference.Trim(),
                StringComparison.Ordinal))
        {
            if (string.IsNullOrEmpty(payment.ProviderReference))
            {
                payment.ProviderReference = request.ProviderReference.Trim();
            }
            else
            {
                return Conflict("The callback provider reference does not match the payment.");
            }
        }
        if (payment.CallbackStatus == PaymentCallbackStatus.Confirmed ||
            payment.CallbackStatus == PaymentCallbackStatus.Rejected)
        {
            if (payment.CallbackPayloadHash == request.PayloadHash.Trim().ToLowerInvariant())
                return Ok(await ToResponseAsync(payment, cancellationToken));
            return Conflict("This callback key has already been used with a different payload.");
        }

        payment.CallbackStatus = request.Status == PaymentCallbackStatus.Confirmed
            ? PaymentCallbackStatus.Confirmed
            : request.Status == PaymentCallbackStatus.Rejected
                ? PaymentCallbackStatus.Rejected
                : PaymentCallbackStatus.Failed;
        payment.CallbackReceivedAt = DateTimeOffset.UtcNow;
        payment.CallbackPayloadHash = request.PayloadHash.Trim().ToLowerInvariant();
        if (payment.CallbackStatus == PaymentCallbackStatus.Confirmed &&
            payment.Status == PaymentTransactionStatus.Pending)
        {
            payment.Status = PaymentTransactionStatus.Confirmed;
            payment.ResolvedAt = payment.CallbackReceivedAt;
        }
        if (payment.CallbackStatus == PaymentCallbackStatus.Rejected &&
            payment.Status == PaymentTransactionStatus.Pending)
        {
            payment.Status = PaymentTransactionStatus.Rejected;
            payment.ResolvedAt = payment.CallbackReceivedAt;
            payment.RejectionReason = NormalizeOptional(request.Notes) ?? "Rejected by payment callback.";
        }
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await ToResponseAsync(payment, cancellationToken));
    }

    [HttpPost("{id:guid}/refund")]
    [Authorize(Policy = PermissionCodes.PaymentsConfirm)]
    public async Task<ActionResult<PaymentTransactionResponse>> Refund(
        Guid id,
        RefundPaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty ||
            !TryParseAmount(request.Amount, out var refundAmount) ||
            refundAmount <= 0)
        {
            return BadRequest("Enter a positive refund amount with at most four decimal places.");
        }
        var payment = await db.PaymentTransactions
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (payment is null) return NotFound();
        if (payment.Status != PaymentTransactionStatus.Confirmed)
            return Conflict("Only confirmed payments can be refunded.");
        if (payment.RequestedById == actor.UserId.Value)
            return Conflict("The staff member who recorded the payment cannot process its refund.");
        if (payment.ReversalIdempotencyKey.HasValue &&
            payment.ReversalIdempotencyKey == request.IdempotencyKey)
        {
            return Ok(await ToResponseAsync(payment, cancellationToken));
        }
        if (payment.ReversalIdempotencyKey.HasValue)
            return Conflict("This payment already has a different refund request key.");

        var remaining = decimal.Round(payment.Amount - payment.RefundedAmount, 4);
        if (refundAmount > remaining)
            return Conflict("The refund amount cannot exceed the remaining refundable payment.");

        payment.RefundedAmount = decimal.Round(payment.RefundedAmount + refundAmount, 4);
        payment.ReversalIdempotencyKey = request.IdempotencyKey;
        payment.RefundProcessedAt = DateTimeOffset.UtcNow;
        payment.RefundProcessedById = actor.UserId.Value;
        payment.Notes = NormalizeOptional(request.Notes) ??
            $"Refund processed: {refundAmount.ToString("0.0####", System.Globalization.CultureInfo.InvariantCulture)}";
        if (payment.RefundedAmount == payment.Amount)
            payment.Status = PaymentTransactionStatus.Reversed;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await ToResponseAsync(payment, cancellationToken));
    }

    private static bool TryParseAmount(string value, out decimal amount)
    {
        amount = 0m;
        return decimal.TryParse(value, out amount) &&
               amount <= 99999999999999.9999m &&
               decimal.Round(amount, 4) == amount;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsSerializationFailure(Exception exception) =>
        exception is PostgresException
        {
            SqlState: PostgresErrorCodes.SerializationFailure
        } ||
        exception is DbUpdateException
        {
            InnerException: PostgresException
            {
                SqlState: PostgresErrorCodes.SerializationFailure
            }
        };

    private async Task<IReadOnlyList<PaymentTransactionResponse>> ToResponsesAsync(
        IReadOnlyCollection<PaymentTransaction> payments,
        CancellationToken cancellationToken)
    {
        var userDisplayNames = await UserDisplayNameResolver.LoadAsync(
            db,
            payments.SelectMany(payment => new Guid?[] { payment.RequestedById, payment.ResolvedById }),
            cancellationToken);

        return payments.Select(payment => ToResponse(payment) with
        {
            RequestedByDisplayName = userDisplayNames.GetValueOrDefault(payment.RequestedById),
            ResolvedByDisplayName = payment.ResolvedById is { } resolvedById
                ? userDisplayNames.GetValueOrDefault(resolvedById)
                : null
        }).ToList();
    }

    private async Task<PaymentTransactionResponse> ToResponseAsync(
        PaymentTransaction payment,
        CancellationToken cancellationToken) =>
        (await ToResponsesAsync(new[] { payment }, cancellationToken))[0];

    private static PaymentTransactionResponse ToResponse(PaymentTransaction payment) =>
        new(
            payment.Id,
            payment.CustomerId,
            payment.DepositAccountId,
            payment.Method,
            payment.Amount.ToString("0.0####", System.Globalization.CultureInfo.InvariantCulture),
            payment.CurrencyCode,
            payment.Reference,
            payment.ProviderName,
            payment.ProviderReference,
            payment.CallbackKey,
            payment.Status,
            payment.RequestedAt,
            payment.RequestedById,
            payment.ResolvedAt,
            payment.ResolvedById,
            payment.Notes,
            payment.RejectionReason,
            payment.IsReconciled,
            payment.ReconciledAt,
            payment.ReconciledById,
            payment.ReconciliationReference,
            payment.CallbackStatus,
            payment.CallbackReceivedAt,
            payment.CallbackPayloadHash,
            payment.RefundedAmount.ToString("0.0####", System.Globalization.CultureInfo.InvariantCulture),
            payment.ReversalIdempotencyKey,
            payment.RefundProcessedAt,
            payment.RefundProcessedById,
            payment.SettlementFundingAccountId,
            payment.DepositLiabilityAccountId,
            payment.SettlementJournalPostingId,
            payment.RefundReversalJournalPostingId);
}
