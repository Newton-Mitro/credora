using System.Data;
using System.Globalization;
using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.Customers;
using Credora.Domain.Memberships;
using Credora.Domain.Organizations;
using Credora.Domain.Shares;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/share-accounts")]
public sealed class ShareAccountsController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    private const decimal MaximumAmount = 99999999999999.9999m;

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.ShareAccountAccess)]
    public async Task<ActionResult<PagedResponse<ShareAccountResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        [FromQuery] Guid? customerId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.ShareAccounts.AsNoTracking()
            .Include(x => x.Member)
                .ThenInclude(x => x!.Customer)
            .Include(x => x.ShareProduct)
            .AsQueryable();
        if (customerId.HasValue)
        {
            query = query.Where(x => x.Member!.CustomerId == customerId.Value);
        }

        var search = pagination.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(x =>
                x.AccountReference.ToLower().Contains(search) ||
                x.Member!.MemberNumber.ToLower().Contains(search) ||
                (x.Member.Customer.FirstName != null && x.Member.Customer.FirstName.ToLower().Contains(search)) ||
                (x.Member.Customer.LastName != null && x.Member.Customer.LastName.ToLower().Contains(search)) ||
                (x.Member.Customer.OrganizationName != null && x.Member.Customer.OrganizationName.ToLower().Contains(search)) ||
                x.ShareProduct!.Name.ToLower().Contains(search));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var accounts = await query
            .OrderBy(x => x.AccountReference)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        var accountIds = accounts.Select(x => x.Id).ToArray();
        var totals = await db.SharePurchaseTransactions
            .Where(x => accountIds.Contains(x.ShareAccountId) && x.Status == SharePurchaseStatus.Posted)
            .GroupBy(x => x.ShareAccountId)
            .Select(x => new
            {
                AccountId = x.Key,
                Units = x.Sum(transaction => transaction.Units),
                Value = x.Sum(transaction => transaction.Amount)
            })
            .ToDictionaryAsync(x => x.AccountId, cancellationToken);

        var response = accounts.Select(account =>
        {
            var totalsForAccount = totals.GetValueOrDefault(account.Id);
            return ToAccountResponse(
                account,
                totalsForAccount?.Units ?? 0m,
                totalsForAccount?.Value ?? 0m);
        }).ToList();
        return Ok(new PagedResponse<ShareAccountResponse>(
            response, pagination.Page, pagination.PageSize, totalCount));
    }

    [HttpGet("transactions/paged")]
    [Authorize(Policy = PermissionCodes.ShareAccountAccess)]
    public async Task<ActionResult<PagedResponse<SharePurchaseTransactionResponse>>> GetTransactionsPaged(
        [FromQuery] PaginationQuery pagination,
        [FromQuery] Guid? customerId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = PurchaseQuery();
        if (customerId.HasValue)
        {
            query = query.Where(x => x.ShareAccount!.Member!.CustomerId == customerId.Value);
        }

        var search = pagination.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(x =>
                x.Reference.ToLower().Contains(search) ||
                x.ShareAccount!.AccountReference.ToLower().Contains(search) ||
                x.ShareAccount.Member!.MemberNumber.ToLower().Contains(search) ||
                x.ShareAccount.Member.Customer!.FirstName != null &&
                x.ShareAccount.Member.Customer.FirstName.ToLower().Contains(search) ||
                x.ShareAccount.Member.Customer!.LastName != null &&
                x.ShareAccount.Member.Customer.LastName.ToLower().Contains(search));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var transactions = await query
            .OrderByDescending(x => x.RecordedAt)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        return Ok(new PagedResponse<SharePurchaseTransactionResponse>(
            transactions.Select(ToPurchaseResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("open-options")]
    [Authorize(Policy = PermissionCodes.ShareAccountOpenAccess)]
    public async Task<ActionResult<ShareAccountOpenOptionsResponse>> GetOpenOptions(
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var memberRows = await (
            from member in db.Members.AsNoTracking()
            join customer in db.Customers.AsNoTracking()
                on new { member.CustomerId, member.OrganizationId }
                equals new { CustomerId = customer.Id, customer.OrganizationId }
            where member.Status == MemberStatus.Active && customer.Status == CustomerStatus.Verified
            orderby member.MemberNumber
            select new
            {
                member.Id,
                CustomerId = customer.Id,
                member.MemberNumber,
                customer.CustomerType,
                customer.OrganizationName,
                customer.FirstName,
                customer.LastName
            })
            .ToListAsync(cancellationToken);
        var members = memberRows.Select(member => new ShareAccountMemberOptionResponse(
            member.Id,
            member.CustomerId,
            member.MemberNumber,
            CustomerName(
                member.CustomerType,
                member.OrganizationName,
                member.FirstName,
                member.LastName))).ToList();

        var now = DateTimeOffset.UtcNow;
        var products = await (
            from product in db.ShareProducts.AsNoTracking()
            join policy in db.ShareProductPolicyVersions.AsNoTracking()
                on new { product.Id, product.OrganizationId }
                equals new { Id = policy.ShareProductId, policy.OrganizationId }
            where product.IsActive &&
                  policy.EffectiveFrom <= now &&
                  (policy.EffectiveTo == null || policy.EffectiveTo > now)
            orderby product.Name
            select new ShareAccountProductOptionResponse(
                product.Id,
                product.Code,
                product.Name,
                policy.ShareClass,
                policy.UnitValue,
                product.CurrencyCode,
                policy.MinimumSubscriptionUnits,
                policy.MaximumSubscriptionUnits))
            .ToListAsync(cancellationToken);

        return Ok(new ShareAccountOpenOptionsResponse(members, products));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.ShareAccountOpenAccess)]
    public async Task<ActionResult<ShareAccountResponse>> OpenAccount(
        CreateShareAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.MemberId == Guid.Empty || request.ShareProductId == Guid.Empty)
        {
            return BadRequest("Select an active member and share product.");
        }

        var member = await db.Members.SingleOrDefaultAsync(
            x => x.Id == request.MemberId && x.Status == MemberStatus.Active,
            cancellationToken);
        if (member is null) return NotFound("An active member was not found in this organization.");
        var customer = await db.Customers.SingleOrDefaultAsync(
            x => x.Id == member.CustomerId && x.Status == CustomerStatus.Verified,
            cancellationToken);
        if (customer is null) return Conflict("The member's customer profile must be KYC-verified.");

        var product = await db.ShareProducts.SingleOrDefaultAsync(
            x => x.Id == request.ShareProductId && x.IsActive,
            cancellationToken);
        if (product is null) return NotFound("An active share product was not found in this organization.");
        var now = DateTimeOffset.UtcNow;
        var policy = await db.ShareProductPolicyVersions
            .Where(x => x.ShareProductId == product.Id &&
                        x.EffectiveFrom <= now &&
                        (x.EffectiveTo == null || x.EffectiveTo > now))
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);
        if (policy is null) return Conflict("The selected share product has no effective policy version.");

        if (await db.ShareAccounts.AnyAsync(
                x => x.MemberId == member.Id && x.ShareProductId == product.Id,
                cancellationToken))
        {
            return Conflict("This member already has an account for the selected share product.");
        }

        var accountId = Guid.NewGuid();
        var account = new ShareAccount
        {
            Id = accountId,
            OrganizationId = organization.OrganizationId.Value,
            MemberId = member.Id,
            ShareProductId = product.Id,
            AccountReference = $"SA-{accountId:N}".ToUpperInvariant(),
            CurrencyCode = product.CurrencyCode,
            OpenedAt = now,
            OpenedById = actor.UserId.Value,
            Member = member,
            ShareProduct = product,
            CreatedAt = now,
            CreatedById = actor.UserId.Value
        };
        member.Customer = customer;
        db.ShareAccounts.Add(account);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            IsUniqueViolation(exception, "IX_share_accounts_OrganizationId_MemberId_ShareProductId"))
        {
            return Conflict("A share account for this member and product already exists.");
        }

        return Ok(ToAccountResponse(account, 0m, 0m));
    }

    [HttpGet("purchase-options")]
    [Authorize(Policy = PermissionCodes.ShareAccountPurchaseAccess)]
    public async Task<ActionResult<SharePurchaseOptionsResponse>> GetPurchaseOptions(
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var now = DateTimeOffset.UtcNow;
        var accounts = await (
            from account in db.ShareAccounts.AsNoTracking()
            join member in db.Members.AsNoTracking()
                on new { account.MemberId, account.OrganizationId }
                equals new { MemberId = member.Id, member.OrganizationId }
            join customer in db.Customers.AsNoTracking()
                on new { member.CustomerId, member.OrganizationId }
                equals new { CustomerId = customer.Id, customer.OrganizationId }
            join product in db.ShareProducts.AsNoTracking()
                on new { account.ShareProductId, account.OrganizationId }
                equals new { ShareProductId = product.Id, product.OrganizationId }
            join policy in db.ShareProductPolicyVersions.AsNoTracking()
                on new { product.Id, product.OrganizationId }
                equals new { Id = policy.ShareProductId, policy.OrganizationId }
            where member.Status == MemberStatus.Active &&
                  customer.Status == CustomerStatus.Verified &&
                  product.IsActive &&
                  policy.EffectiveFrom <= now &&
                  (policy.EffectiveTo == null || policy.EffectiveTo > now)
            orderby member.MemberNumber, product.Name
            select new
            {
                account.Id,
                account.AccountReference,
                MemberId = member.Id,
                member.MemberNumber,
                customer.CustomerType,
                customer.OrganizationName,
                customer.FirstName,
                customer.LastName,
                ShareProductId = product.Id,
                ShareProductName = product.Name,
                policy.ShareClass,
                policy.UnitValue,
                product.CurrencyCode,
                policy.MinimumSubscriptionUnits,
                policy.MaximumSubscriptionUnits
            })
            .ToListAsync(cancellationToken);
        return Ok(new SharePurchaseOptionsResponse(accounts.Select(account =>
            new SharePurchaseAccountOptionResponse(
                account.Id,
                account.AccountReference,
                account.MemberId,
                account.MemberNumber,
                CustomerName(
                    account.CustomerType,
                    account.OrganizationName,
                    account.FirstName,
                    account.LastName),
                account.ShareProductId,
                account.ShareProductName,
                account.ShareClass,
                account.UnitValue,
                account.CurrencyCode,
                account.MinimumSubscriptionUnits,
                account.MaximumSubscriptionUnits)).ToList()));
    }

    [HttpPost("purchases")]
    [Authorize(Policy = PermissionCodes.ShareAccountPurchaseAccess)]
    public async Task<ActionResult<SharePurchaseTransactionResponse>> CreatePurchase(
        CreateSharePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.ShareAccountId == Guid.Empty ||
            request.TellerSessionId == Guid.Empty ||
            request.IdempotencyKey == Guid.Empty ||
            !TryParseUnits(request.Units, out var units) ||
            units <= 0 ||
            request.Notes?.Trim().Length is > 500)
        {
            return BadRequest("Select a share account and teller session; enter positive share units with at most four decimal places.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var existing = await PurchaseQuery()
                .SingleOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
            if (existing is not null)
            {
                if (existing.RecordedById == actor.UserId.Value &&
                    existing.ShareAccountId == request.ShareAccountId &&
                    existing.TellerSessionId == request.TellerSessionId &&
                    existing.Units == units &&
                    existing.Notes == NormalizeOptional(request.Notes))
                {
                    return Ok(ToPurchaseResponse(existing));
                }
                return Conflict("This purchase request key has already been used.");
            }

            var account = await db.ShareAccounts.SingleOrDefaultAsync(
                x => x.Id == request.ShareAccountId,
                cancellationToken);
            if (account is null) return NotFound("The share account was not found in this organization.");
            var member = await db.Members.SingleOrDefaultAsync(
                x => x.Id == account.MemberId && x.Status == MemberStatus.Active,
                cancellationToken);
            if (member is null) return Conflict("Only active members can purchase shares.");
            var customer = await db.Customers.SingleOrDefaultAsync(
                x => x.Id == member.CustomerId && x.Status == CustomerStatus.Verified,
                cancellationToken);
            if (customer is null) return Conflict("The member's customer profile must remain KYC-verified.");
            member.Customer = customer;

            var product = await db.ShareProducts.SingleOrDefaultAsync(
                x => x.Id == account.ShareProductId && x.IsActive,
                cancellationToken);
            if (product is null) return NotFound("An active share product was not found in this organization.");
            var now = DateTimeOffset.UtcNow;
            var policy = await db.ShareProductPolicyVersions
                .Where(x => x.ShareProductId == product.Id &&
                            x.EffectiveFrom <= now &&
                            (x.EffectiveTo == null || x.EffectiveTo > now))
                .OrderByDescending(x => x.EffectiveFrom)
                .FirstOrDefaultAsync(cancellationToken);
            if (policy is null) return Conflict("The selected share product has no effective policy version.");
            if (policy.MinimumSubscriptionUnits is decimal minimum && units < minimum)
            {
                return BadRequest("The purchase is below the product's minimum share units.");
            }

            if (account.CurrencyCode != product.CurrencyCode)
            {
                return Conflict("The existing share account currency no longer matches its product.");
            }
            account.Member = member;
            account.ShareProduct = product;

            var session = await db.TellerSessions
                .Include(x => x.BranchBusinessDay)
                    .ThenInclude(x => x!.Branch)
                .SingleOrDefaultAsync(x => x.Id == request.TellerSessionId, cancellationToken);
            if (session is null) return NotFound("The teller session was not found in this organization.");
            var businessDay = session.BranchBusinessDay;
            var branch = businessDay?.Branch;
            if (session.TellerUserId != actor.UserId.Value) return Forbid();
            if (session.IsClosed || businessDay?.IsClosed != false || branch?.IsActive != true)
            {
                return Conflict("Share purchases can only be recorded in your open teller session and business day.");
            }
            if (session.CurrencyCode != product.CurrencyCode)
            {
                return Conflict("The share product and teller session currencies must match.");
            }
            if (!branch.CashAccountId.HasValue)
            {
                return Conflict("Configure an eligible cash asset account for the teller's branch before recording share purchases.");
            }

            var accountingPeriodIsOpen = await db.AccountingPeriods.AnyAsync(
                x => !x.IsClosed &&
                     x.StartDate <= businessDay.BusinessDate &&
                     x.EndDate >= businessDay.BusinessDate,
                cancellationToken);
            if (!accountingPeriodIsOpen)
            {
                return Conflict("The business date must fall within an open accounting period.");
            }

            var cashAccountId = branch.CashAccountId.Value;
            var shareCapitalAccountId = await db.ChartOfAccounts
                .Where(x => x.Code == "3100" && x.AccountType == ChartAccountType.Equity)
                .Select(x => x.Id)
                .SingleOrDefaultAsync(cancellationToken);
            if (shareCapitalAccountId == Guid.Empty)
            {
                return Conflict("Configure the Member share capital equity account (code 3100) before recording purchases.");
            }
            var eligibleAccounts = await db.ChartOfAccounts.CountAsync(
                x => (x.Id == cashAccountId && x.AccountType == ChartAccountType.Asset ||
                      x.Id == shareCapitalAccountId && x.AccountType == ChartAccountType.Equity) &&
                     x.IsActive &&
                     x.AllowDirectPosting,
                cancellationToken);
            if (eligibleAccounts != 2)
            {
                return Conflict("The branch cash and member share capital accounts must be active, posting-enabled accounts of the correct type.");
            }

            var existingUnits = await db.SharePurchaseTransactions
                .Where(x => x.ShareAccountId == account.Id &&
                            (x.Status == SharePurchaseStatus.Posted ||
                             x.Status == SharePurchaseStatus.PendingApproval))
                .SumAsync(x => (decimal?)x.Units, cancellationToken) ?? 0m;
            if (policy.MaximumSubscriptionUnits is decimal maximum &&
                existingUnits + units > maximum)
            {
                return Conflict("The purchase would exceed the share product's maximum holding units.");
            }

            var amount = decimal.Round(units * policy.UnitValue, 4);
            if (amount <= 0 || amount > MaximumAmount)
            {
                return BadRequest("The purchase amount exceeds the supported range.");
            }

            var purchase = new SharePurchaseTransaction
            {
                Id = Guid.NewGuid(),
                OrganizationId = organization.OrganizationId.Value,
                ShareAccountId = account.Id,
                TellerSessionId = session.Id,
                CashAccountId = cashAccountId,
                ShareCapitalAccountId = shareCapitalAccountId,
                IdempotencyKey = request.IdempotencyKey,
                Units = units,
                UnitValue = policy.UnitValue,
                Amount = amount,
                CurrencyCode = product.CurrencyCode,
                Status = SharePurchaseStatus.PendingApproval,
                Reference = $"SPT-{Guid.NewGuid():N}".ToUpperInvariant(),
                Notes = NormalizeOptional(request.Notes),
                RecordedAt = now,
                RecordedById = actor.UserId.Value,
                ShareAccount = account,
                TellerSession = session,
                CreatedAt = now,
                CreatedById = actor.UserId.Value
            };
            db.SharePurchaseTransactions.Add(purchase);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            purchase.ShareAccount = account;
            purchase.TellerSession = session;
            return Ok(ToPurchaseResponse(purchase));
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception, "IX_share_purchase_transactions_OrganizationId_IdempotencyKey"))
        {
            return Conflict("This purchase request key has already been used.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The share account or teller session changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("transactions/{id:guid}/approve")]
    [Authorize(Policy = PermissionCodes.ShareAccountApprovalAccess)]
    public async Task<ActionResult<SharePurchaseTransactionResponse>> ApprovePurchase(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var purchase = await PurchaseQuery().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (purchase is null) return NotFound();
            if (purchase.Status == SharePurchaseStatus.Posted && purchase.ResolvedById == actor.UserId.Value)
            {
                return Ok(ToPurchaseResponse(purchase));
            }
            if (purchase.Status != SharePurchaseStatus.PendingApproval)
            {
                return Conflict("Only a pending share purchase can be approved.");
            }
            if (purchase.RecordedById == actor.UserId.Value)
            {
                return Conflict("The staff member who recorded the purchase cannot approve it.");
            }

            var account = purchase.ShareAccount!;
            var member = account.Member!;
            var customer = member.Customer!;
            var product = account.ShareProduct!;
            var session = purchase.TellerSession!;
            var businessDay = session.BranchBusinessDay!;
            var branch = businessDay.Branch!;
            if (member.Status != MemberStatus.Active ||
                customer.Status != CustomerStatus.Verified ||
                !product.IsActive)
            {
                return Conflict("The member, verified customer, and share product must remain eligible to approve the purchase.");
            }
            if (session.IsClosed || businessDay.IsClosed || !branch.IsActive)
            {
                return Conflict("The teller session and business day must remain open to approve this purchase.");
            }
            if (session.CurrencyCode != purchase.CurrencyCode ||
                !branch.CashAccountId.HasValue ||
                branch.CashAccountId.Value != purchase.CashAccountId)
            {
                return Conflict("The purchase's teller cash account and currency must remain valid.");
            }
            if (!await db.AccountingPeriods.AnyAsync(
                    x => !x.IsClosed &&
                         x.StartDate <= businessDay.BusinessDate &&
                         x.EndDate >= businessDay.BusinessDate,
                    cancellationToken))
            {
                return Conflict("The business date must fall within an open accounting period.");
            }
            var eligibleAccounts = await db.ChartOfAccounts.CountAsync(
                x => (x.Id == purchase.CashAccountId && x.AccountType == ChartAccountType.Asset ||
                      x.Id == purchase.ShareCapitalAccountId && x.AccountType == ChartAccountType.Equity) &&
                     x.IsActive &&
                     x.AllowDirectPosting,
                cancellationToken);
            if (eligibleAccounts != 2)
            {
                return Conflict("The purchase's cash and share capital accounts must remain active, posting-enabled accounts of the correct type.");
            }

            var approvalTime = DateTimeOffset.UtcNow;
            var latestPolicy = await db.ShareProductPolicyVersions
                .Where(x => x.ShareProductId == product.Id &&
                            x.EffectiveFrom <= approvalTime &&
                            (x.EffectiveTo == null || x.EffectiveTo > approvalTime))
                .OrderByDescending(x => x.EffectiveFrom)
                .FirstOrDefaultAsync(cancellationToken);
            if (latestPolicy is null)
            {
                return Conflict("The share product no longer has an effective purchase policy.");
            }
            if (latestPolicy.MaximumSubscriptionUnits is decimal maximum)
            {
                var existingUnits = await db.SharePurchaseTransactions
                    .Where(x => x.ShareAccountId == account.Id &&
                                (x.Status == SharePurchaseStatus.Posted ||
                                 x.Status == SharePurchaseStatus.PendingApproval))
                    .SumAsync(x => (decimal?)x.Units, cancellationToken) ?? 0m;
                if (existingUnits > maximum)
                {
                    return Conflict("The share account would exceed the current product maximum holding.");
                }
            }

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var description = $"Share purchase for {account.AccountReference}";
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = purchase.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = purchase.CashAccountId,
                    Side = JournalEntrySide.Debit,
                    Amount = purchase.Amount,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = purchase.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = purchase.ShareCapitalAccountId,
                    Side = JournalEntrySide.Credit,
                    Amount = purchase.Amount,
                    Description = description
                }
            };
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = purchase.OrganizationId,
                BranchId = businessDay.BranchId,
                TransactionDate = businessDay.BusinessDate,
                Description = description,
                Reference = purchase.Reference,
                CurrencyCode = purchase.CurrencyCode,
                Status = JournalVoucherStatus.Posted,
                CreatedById = purchase.RecordedById,
                Lines = lines
            };
            var posting = new JournalPosting
            {
                Id = postingId,
                OrganizationId = purchase.OrganizationId,
                BranchId = businessDay.BranchId,
                JournalVoucherId = voucherId,
                PostingDate = businessDay.BusinessDate,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = Guid.NewGuid(),
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = purchase.OrganizationId,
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
            purchase.Approve(actor.UserId.Value, DateTimeOffset.UtcNow, posting.Id);
            purchase.JournalPosting = posting;
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(ToPurchaseResponse(purchase));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The purchase was resolved by another user. Reload the share purchase queue.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The share account or teller cash balance changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("transactions/{id:guid}/reject")]
    [Authorize(Policy = PermissionCodes.ShareAccountApprovalAccess)]
    public async Task<ActionResult<SharePurchaseTransactionResponse>> RejectPurchase(
        Guid id,
        RejectSharePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
        {
            return BadRequest("A rejection reason is required and must be at most 500 characters.");
        }

        var purchase = await PurchaseQuery().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (purchase is null) return NotFound();
        try
        {
            purchase.Reject(actor.UserId.Value, DateTimeOffset.UtcNow, request.Reason);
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
            return Conflict("The purchase was resolved by another user. Reload the share purchase queue.");
        }
        return Ok(ToPurchaseResponse(purchase));
    }

    private IQueryable<SharePurchaseTransaction> PurchaseQuery() =>
        db.SharePurchaseTransactions.AsSplitQuery()
            .Include(x => x.ShareAccount)
                .ThenInclude(x => x!.Member)
                    .ThenInclude(x => x!.Customer)
            .Include(x => x.ShareAccount)
                .ThenInclude(x => x!.ShareProduct)
            .Include(x => x.TellerSession)
                .ThenInclude(x => x!.BranchBusinessDay)
                    .ThenInclude(x => x!.Branch);

    private static ShareAccountResponse ToAccountResponse(
        ShareAccount account,
        decimal currentUnits,
        decimal currentValue)
    {
        var member = account.Member!;
        return new ShareAccountResponse(
            account.Id,
            member.Id,
            member.MemberNumber,
            member.CustomerId,
            CustomerName(member.Customer!),
            account.ShareProductId,
            account.ShareProduct!.Name,
            account.ShareProduct.ShareClass,
            account.AccountReference,
            account.CurrencyCode,
            currentUnits,
            currentValue,
            account.OpenedAt);
    }

    private static SharePurchaseTransactionResponse ToPurchaseResponse(SharePurchaseTransaction purchase)
    {
        var account = purchase.ShareAccount!;
        var member = account.Member!;
        var session = purchase.TellerSession!;
        var businessDay = session.BranchBusinessDay!;
        return new SharePurchaseTransactionResponse(
            purchase.Id,
            account.Id,
            account.AccountReference,
            member.Id,
            member.MemberNumber,
            CustomerName(member.Customer!),
            account.ShareProductId,
            account.ShareProduct!.Name,
            session.Id,
            businessDay.Branch!.Name,
            businessDay.BusinessDate,
            purchase.Units,
            purchase.UnitValue,
            purchase.Amount,
            purchase.CurrencyCode,
            purchase.Status,
            purchase.Reference,
            purchase.Notes,
            purchase.RecordedAt,
            purchase.RecordedById,
            purchase.ResolvedAt,
            purchase.ResolvedById,
            purchase.RejectionReason,
            purchase.JournalPostingId);
    }

    private static string CustomerName(Customer customer) =>
        CustomerName(
            customer.CustomerType,
            customer.OrganizationName,
            customer.FirstName,
            customer.LastName);

    private static string CustomerName(
        CustomerType customerType,
        string? organizationName,
        string? firstName,
        string? lastName) =>
        customerType == CustomerType.Organization
            ? organizationName ?? string.Empty
            : string.Join(' ', new[] { firstName, lastName }
                .Where(value => !string.IsNullOrWhiteSpace(value)));

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool TryParseUnits(string value, out decimal units) =>
        decimal.TryParse(
            value,
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out units) &&
        decimal.Round(units, 4) == units;

    private async Task<IDbContextTransaction?> BeginSerializableTransactionAsync(
        CancellationToken cancellationToken) =>
        db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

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
