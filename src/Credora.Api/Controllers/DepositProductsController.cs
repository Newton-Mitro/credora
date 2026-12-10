using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.Deposits;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/deposit-products")]
public sealed class DepositProductsController(CredoraDbContext db, IOrganizationContext organization) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.DepositProductAccess)]
    public async Task<ActionResult<IReadOnlyList<DepositProductResponse>>> GetAll(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var products = await db.DepositProducts.AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return Ok(products.Select(ToResponse).ToList());
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.DepositProductAccess)]
    public async Task<ActionResult<PagedResponse<DepositProductResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.DepositProducts.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var products = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<DepositProductResponse>(
            products.Select(ToResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionCodes.DepositProductAccess)]
    public async Task<ActionResult<DepositProductResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var product = await db.DepositProducts.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return product is null ? NotFound() : Ok(ToResponse(product));
    }

    [HttpGet("{id:guid}/policy-history")]
    [Authorize(Policy = PermissionCodes.DepositProductAccess)]
    public async Task<ActionResult<IReadOnlyList<DepositProductPolicyVersionResponse>>> GetPolicyHistory(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var productExists = await db.DepositProducts.AnyAsync(x => x.Id == id, cancellationToken);
        if (!productExists) return NotFound();

        var versions = await db.DepositProductPolicyVersions.AsNoTracking()
            .Where(x => x.DepositProductId == id)
            .OrderByDescending(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken);
        return Ok(versions.Select(ToPolicyVersionResponse).ToList());
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.DepositProductManage)]
    public async Task<ActionResult<DepositProductResponse>> Create(
        CreateDepositProductRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!Enum.IsDefined(request.Type)) return BadRequest("Select a valid deposit product type.");
        if (!DepositProductPolicyValidation.IsValid(
                request.AnnualInterestRatePercent, request.InterestCalculationMethod,
                request.InterestCreditFrequency, request.MinimumBalance, request.MaximumBalance,
                request.MinimumTermMonths, request.MaximumTermMonths, request.MaturityInstruction,
                request.EarlyWithdrawalPenaltyPercent))
        {
            return BadRequest("Deposit policy values are invalid.");
        }
        var now = DateTimeOffset.UtcNow;
        var effectiveFrom = request.PolicyEffectiveFrom ?? now;
        if (effectiveFrom < now)
        {
            return BadRequest("Policy effective time must be now or in the future.");
        }
        if (request.Name.Trim().Length is < 2 or > 120)
        {
            return BadRequest("Product name must be between 2 and 120 characters.");
        }
        if (request.DepositLiabilityAccountId.HasValue &&
            !await HasEligibleAccountAsync(
                request.DepositLiabilityAccountId.Value,
                ChartAccountType.Liability,
                cancellationToken))
        {
            return BadRequest("The deposit liability account must be an active, posting-enabled liability account in this organization.");
        }

        var code = request.Code.Trim().ToUpperInvariant();
        if (code.Length is < 2 or > 30) return BadRequest("Product code must be between 2 and 30 characters.");

        var organizationId = organization.OrganizationId.Value;
        var currencyCode = await db.Organizations.AsNoTracking()
            .Where(x => x.Id == organizationId)
            .Select(x => x.CurrencyCode)
            .SingleOrDefaultAsync(cancellationToken);
        if (currencyCode is null) return NotFound("Organization not found.");

        if (await db.DepositProducts.AnyAsync(x => x.Code == code, cancellationToken))
        {
            return Conflict("A deposit product with this code already exists in the organization.");
        }

        var product = new DepositProduct
        {
            OrganizationId = organizationId,
            Code = code,
            Name = request.Name.Trim(),
            Type = request.Type,
            CurrencyCode = currencyCode.ToUpperInvariant(),
            AnnualInterestRatePercent = request.AnnualInterestRatePercent,
            InterestCalculationMethod = request.InterestCalculationMethod,
            InterestCreditFrequency = request.InterestCreditFrequency,
            MinimumBalance = request.MinimumBalance,
            MaximumBalance = request.MaximumBalance,
            MinimumTermMonths = request.MinimumTermMonths,
            MaximumTermMonths = request.MaximumTermMonths,
            MaturityInstruction = request.MaturityInstruction,
            AllowEarlyWithdrawal = request.AllowEarlyWithdrawal,
            EarlyWithdrawalPenaltyPercent = request.EarlyWithdrawalPenaltyPercent,
            DepositLiabilityAccountId = request.DepositLiabilityAccountId
        };
        db.DepositProducts.Add(product);
        db.DepositProductPolicyVersions.Add(
            DepositProductPolicyVersion.FromProduct(product, effectiveFrom));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_deposit_products_OrganizationId_Code"
            })
        {
            return Conflict("A deposit product with this code already exists in the organization.");
        }

        return Ok(ToResponse(product));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCodes.DepositProductManage)]
    public async Task<ActionResult<DepositProductResponse>> Update(
        Guid id,
        UpdateDepositProductRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!Enum.IsDefined(request.Type)) return BadRequest("Select a valid deposit product type.");
        if (!DepositProductPolicyValidation.IsValid(
                request.AnnualInterestRatePercent, request.InterestCalculationMethod,
                request.InterestCreditFrequency, request.MinimumBalance, request.MaximumBalance,
                request.MinimumTermMonths, request.MaximumTermMonths, request.MaturityInstruction,
                request.EarlyWithdrawalPenaltyPercent))
        {
            return BadRequest("Deposit policy values are invalid.");
        }
        if (request.Name.Trim().Length is < 2 or > 120)
        {
            return BadRequest("Product name must be between 2 and 120 characters.");
        }
        if (request.DepositLiabilityAccountId.HasValue &&
            !await HasEligibleAccountAsync(
                request.DepositLiabilityAccountId.Value,
                ChartAccountType.Liability,
                cancellationToken))
        {
            return BadRequest("The deposit liability account must be an active, posting-enabled liability account in this organization.");
        }

        var product = await db.DepositProducts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (product is null) return NotFound();

        var latestVersion = await db.DepositProductPolicyVersions
            .Where(x => x.DepositProductId == id)
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);

        product.Name = request.Name.Trim();
        product.Type = request.Type;
        product.AnnualInterestRatePercent = request.AnnualInterestRatePercent;
        product.InterestCalculationMethod = request.InterestCalculationMethod;
        product.InterestCreditFrequency = request.InterestCreditFrequency;
        product.MinimumBalance = request.MinimumBalance;
        product.MaximumBalance = request.MaximumBalance;
        product.MinimumTermMonths = request.MinimumTermMonths;
        product.MaximumTermMonths = request.MaximumTermMonths;
        product.MaturityInstruction = request.MaturityInstruction;
        product.AllowEarlyWithdrawal = request.AllowEarlyWithdrawal;
        product.EarlyWithdrawalPenaltyPercent = request.EarlyWithdrawalPenaltyPercent;
        product.DepositLiabilityAccountId = request.DepositLiabilityAccountId;
        if (latestVersion is null || !latestVersion.Matches(product))
        {
            var now = DateTimeOffset.UtcNow;
            var effectiveFrom = request.PolicyEffectiveFrom ?? now;
            if (effectiveFrom < now)
            {
                return BadRequest("Policy effective time must be now or in the future.");
            }
            if (latestVersion is not null && effectiveFrom <= latestVersion.EffectiveFrom)
            {
                return Conflict("Policy effective time must be later than the latest scheduled version.");
            }

            if (latestVersion is not null && latestVersion.EffectiveTo is null)
            {
                latestVersion.CloseAt(effectiveFrom);
            }

            db.DepositProductPolicyVersions.Add(
                DepositProductPolicyVersion.FromProduct(product, effectiveFrom));
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(product));
    }

    [HttpPatch("{id:guid}/active")]
    [Authorize(Policy = PermissionCodes.DepositProductManage)]
    public async Task<ActionResult<DepositProductResponse>> SetActive(
        Guid id,
        SetDepositProductActiveRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var product = await db.DepositProducts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (product is null) return NotFound();

        product.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(product));
    }

    private static DepositProductResponse ToResponse(DepositProduct product) => new(
        product.Id,
        product.Code,
        product.Name,
        product.Type,
        product.CurrencyCode,
        product.IsActive,
        product.AnnualInterestRatePercent,
        product.InterestCalculationMethod,
        product.InterestCreditFrequency,
        product.MinimumBalance,
        product.MaximumBalance,
        product.MinimumTermMonths,
        product.MaximumTermMonths,
        product.MaturityInstruction,
        product.AllowEarlyWithdrawal,
        product.EarlyWithdrawalPenaltyPercent,
        product.DepositLiabilityAccountId,
        product.CreatedAt);

    private static DepositProductPolicyVersionResponse ToPolicyVersionResponse(
        DepositProductPolicyVersion version) => new(
        version.Id,
        version.DepositProductId,
        version.Type,
        version.AnnualInterestRatePercent,
        version.InterestCalculationMethod,
        version.InterestCreditFrequency,
        version.MinimumBalance,
        version.MaximumBalance,
        version.MinimumTermMonths,
        version.MaximumTermMonths,
        version.MaturityInstruction,
        version.AllowEarlyWithdrawal,
        version.EarlyWithdrawalPenaltyPercent,
        version.EffectiveFrom,
        version.EffectiveTo,
        version.CreatedAt,
        version.CreatedById);

    private Task<bool> HasEligibleAccountAsync(
        Guid accountId,
        ChartAccountType accountType,
        CancellationToken cancellationToken) =>
        db.ChartOfAccounts.AnyAsync(
            account => account.Id == accountId &&
                       account.IsActive &&
                       account.AllowDirectPosting &&
                       account.AccountType == accountType,
            cancellationToken);
}
