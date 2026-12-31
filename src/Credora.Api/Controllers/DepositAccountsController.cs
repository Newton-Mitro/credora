using Credora.Api;
using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/deposit-accounts")]
public sealed class DepositAccountsController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.DepositAccountAccess)]
    public async Task<ActionResult<PagedResponse<DepositAccountResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        [FromQuery] Guid? customerId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.DepositAccounts.AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Product)
            .Include(x => x.OpeningDecision)
            .AsQueryable();
        if (customerId.HasValue)
        {
            query = query.Where(account => account.CustomerId == customerId.Value);
        }
        var search = pagination.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(account =>
                account.AccountReference.ToLower().Contains(search) ||
                (account.Customer.OrganizationName != null &&
                 account.Customer.OrganizationName.ToLower().Contains(search)) ||
                (account.Customer.FirstName != null && account.Customer.FirstName.ToLower().Contains(search)) ||
                (account.Customer.LastName != null && account.Customer.LastName.ToLower().Contains(search)) ||
                account.Product.Name.ToLower().Contains(search));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var accounts = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        var accountIds = accounts.Select(x => x.Id).ToArray();
        var postedTransactions = await db.DepositCashTransactions
            .Where(x => accountIds.Contains(x.DepositAccountId) &&
                        x.Status == DepositCashTransactionStatus.Posted)
            .GroupBy(x => x.DepositAccountId)
            .Select(x => new
            {
                AccountId = x.Key,
                BalanceChange = x.Sum(transaction =>
                    transaction.Type == DepositCashTransactionType.Deposit
                        ? transaction.Amount
                        : -transaction.Amount)
            })
            .ToDictionaryAsync(x => x.AccountId, x => x.BalanceChange, cancellationToken);
        var approverDisplayNames = await UserDisplayNameResolver.LoadAsync(
            db,
            accounts.Select(account => account.OpeningDecision?.ApproverUserId),
            cancellationToken);

        return Ok(new PagedResponse<DepositAccountResponse>(
            accounts.Select(account => ToResponse(
                account,
                account.OpeningBalance + postedTransactions.GetValueOrDefault(account.Id),
                account.OpeningDecision?.ApproverUserId is { } approverUserId
                    ? approverDisplayNames.GetValueOrDefault(approverUserId)
                    : null)).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.DepositAccountOpenAccess)]
    public async Task<ActionResult<DepositAccountResponse>> Open(
        CreateDepositAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (!OrganizationBranchAssignment.CanSelect(request.BranchId, actor.AssignedBranchId, User))
            return Forbid();
        var branchId = OrganizationBranchAssignment.ForCreate(request.BranchId, actor.AssignedBranchId);
        if (!await OrganizationBranchValidator.IsValidAsync(db, branchId, cancellationToken))
        {
            return BadRequest("The selected branch was not found in the active organization.");
        }
        if (request.CustomerId == Guid.Empty || request.DepositProductId == Guid.Empty)
        {
            return BadRequest("Select a customer and deposit product.");
        }

        var customer = await db.Customers.SingleOrDefaultAsync(
            x => x.Id == request.CustomerId,
            cancellationToken);
        if (customer is null) return NotFound("Customer was not found in the active organization.");
        if (customer.Status != CustomerStatus.Verified)
        {
            return Conflict("Only KYC-verified customers can request a deposit account.");
        }

        var product = await db.DepositProducts.SingleOrDefaultAsync(
            x => x.Id == request.DepositProductId,
            cancellationToken);
        if (product is null) return NotFound("Deposit product was not found in the active organization.");
        if (!product.IsActive)
        {
            return Conflict("Only active deposit products can be used to open an account.");
        }

        var now = DateTimeOffset.UtcNow;
        var policyVersion = await db.DepositProductPolicyVersions
            .Where(x => x.DepositProductId == product.Id &&
                        x.EffectiveFrom <= now &&
                        (x.EffectiveTo == null || x.EffectiveTo > now))
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);
        if (policyVersion is null)
        {
            return Conflict("No deposit policy version is effective for this product.");
        }

        var accountId = Guid.NewGuid();
        var account = new DepositAccount
        {
            Id = accountId,
            OrganizationId = organization.OrganizationId.Value,
            BranchId = branchId,
            CustomerId = customer.Id,
            DepositProductId = product.Id,
            DepositProductPolicyVersionId = policyVersion.Id,
            AccountReference = $"DA-{accountId:N}".ToUpperInvariant(),
            CurrencyCode = product.CurrencyCode,
            OpeningBalance = 0m
        };
        db.DepositAccounts.Add(account);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception, "IX_deposit_accounts_OrganizationId_AccountReference"))
        {
            return Conflict("The account reference could not be reserved. Try opening the account again.");
        }

        account.Customer = customer;
        account.Product = product;
        account.PolicyVersion = policyVersion;
        return Ok(await ToResponseAsync(account, null, cancellationToken));
    }

    [HttpPost("{id:guid}/opening-decision")]
    [Authorize(Policy = PermissionCodes.DepositAccountApprovalAccess)]
    public async Task<ActionResult<DepositAccountResponse>> RecordOpeningDecision(
        Guid id,
        DepositAccountOpeningDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.Decision is not { } decision || !Enum.IsDefined(decision))
        {
            return BadRequest("Select a valid account-opening decision.");
        }
        if (string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 1000)
        {
            return BadRequest("Decision notes are required and cannot exceed 1000 characters.");
        }

        var account = await db.DepositAccounts
            .Include(x => x.Customer)
            .Include(x => x.Product)
            .Include(x => x.PolicyVersion)
            .Include(x => x.OpeningDecision)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (account is null) return NotFound();
        if (account.CreatedById.HasValue &&
            account.CreatedById.Value == actor.UserId.Value)
        {
            return Conflict("The account opener cannot approve or reject this account. Ask another authorized staff member.");
        }
        if (account.Status != DepositAccountStatus.PendingApproval ||
            account.OpeningDecision is not null)
        {
            return Conflict("This account is no longer pending. Refresh the account queue.");
        }

        if (decision == DepositAccountDecision.Approved)
        {
            if (account.Customer.Status != CustomerStatus.Verified)
            {
                return Conflict("The customer must remain KYC-verified when the account is approved.");
            }
            if (!account.Product.IsActive)
            {
                return Conflict("The deposit product must remain active when the account is approved.");
            }
        }

        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        try
        {
            var now = DateTimeOffset.UtcNow;
            var status = decision == DepositAccountDecision.Approved
                ? "Active"
                : "Declined";
            var decisionText = decision == DepositAccountDecision.Approved
                ? "Approved"
                : "Rejected";

            var updated = await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                UPDATE "deposit_accounts"
                SET "Status" = {status},
                    "Revision" = "Revision" + 1,
                    "UpdatedAt" = {now},
                    "UpdatedById" = {actor.UserId.Value}
                WHERE "Id" = {id}
                  AND "OrganizationId" = {organization.OrganizationId.Value}
                  AND "Status" = 'PendingApproval'
                """,
                cancellationToken);
            if (updated != 1)
            {
                return Conflict("This account is no longer pending. Refresh the account queue.");
            }

            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO "deposit_account_opening_decisions"
                    ("Id", "DepositAccountId", "OrganizationId", "Decision",
                     "ApproverUserId", "DecidedAt", "Notes", "CreatedAt",
                     "UpdatedAt", "CreatedById", "UpdatedById")
                VALUES
                    ({Guid.NewGuid()}, {id}, {organization.OrganizationId.Value}, {decisionText},
                     {actor.UserId.Value}, {now}, {request.Notes.Trim()}, {now},
                     {now}, {actor.UserId.Value}, {actor.UserId.Value})
                """,
                cancellationToken);

            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        }
        catch (PostgresException exception) when (
            exception.SqlState == PostgresErrorCodes.UniqueViolation &&
            exception.ConstraintName == "UX_deposit_account_opening_decision")
        {
            return Conflict("This account is no longer pending. Refresh the account queue.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The account decision changed concurrently. Refresh the account queue.");
        }

        account = await db.DepositAccounts
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Product)
            .Include(x => x.PolicyVersion)
            .Include(x => x.OpeningDecision)
            .SingleAsync(x => x.Id == id, cancellationToken);
        return Ok(await ToResponseAsync(account, null, cancellationToken));
    }

    private async Task<DepositAccountResponse> ToResponseAsync(
        DepositAccount account,
        decimal? currentBalance,
        CancellationToken cancellationToken)
    {
        var approverDisplayNames = await UserDisplayNameResolver.LoadAsync(
            db,
            new Guid?[] { account.OpeningDecision?.ApproverUserId },
            cancellationToken);
        return ToResponse(
            account,
            currentBalance,
            account.OpeningDecision?.ApproverUserId is { } approverUserId
                ? approverDisplayNames.GetValueOrDefault(approverUserId)
                : null);
    }

    private static DepositAccountResponse ToResponse(
        DepositAccount account,
        decimal? currentBalance = null,
        string? approverDisplayName = null)
    {
        var customerName = account.Customer.CustomerType == CustomerType.Organization
            ? account.Customer.OrganizationName ?? string.Empty
            : string.Join(' ', new[] { account.Customer.FirstName, account.Customer.LastName }
                .Where(x => !string.IsNullOrWhiteSpace(x)));
        var decision = account.OpeningDecision is null
            ? null
            : new DepositAccountOpeningDecisionResponse(
                account.OpeningDecision.Decision,
                account.OpeningDecision.ApproverUserId,
                account.OpeningDecision.DecidedAt,
                account.OpeningDecision.Notes,
                approverDisplayName);

        return new DepositAccountResponse(
            account.Id,
            account.CustomerId,
            customerName,
            account.DepositProductId,
            account.Product.Name,
            account.Product.Type,
            account.AccountReference,
            account.CurrencyCode,
            account.OpeningBalance,
            currentBalance ?? account.OpeningBalance,
            account.DepositProductPolicyVersionId,
            account.Status,
            account.CreatedAt,
            account.CreatedById,
            decision,
            account.BranchId);
    }

    private static bool IsUniqueViolation(DbUpdateException exception, string constraintName) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: var name
        } && name == constraintName;

    private static bool IsSerializationFailure(Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } ||
        exception is DbUpdateException
        {
            InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
        };
}
