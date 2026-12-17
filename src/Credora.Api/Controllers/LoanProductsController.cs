using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.Loans;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/loan-products")]
public sealed class LoanProductsController(CredoraDbContext db, IOrganizationContext organization) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.LoanProductAccess)]
    public async Task<ActionResult<IReadOnlyList<LoanProductResponse>>> GetAll(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var products = await db.LoanProducts.AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return Ok(products.Select(ToResponse).ToList());
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.LoanProductAccess)]
    public async Task<ActionResult<PagedResponse<LoanProductResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.LoanProducts.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var products = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<LoanProductResponse>(
            products.Select(ToResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionCodes.LoanProductAccess)]
    public async Task<ActionResult<LoanProductResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var product = await db.LoanProducts.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return product is null ? NotFound() : Ok(ToResponse(product));
    }

    [HttpGet("{id:guid}/policy-history")]
    [Authorize(Policy = PermissionCodes.LoanProductAccess)]
    public async Task<ActionResult<IReadOnlyList<LoanProductPolicyVersionResponse>>> GetPolicyHistory(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var productExists = await db.LoanProducts.AnyAsync(x => x.Id == id, cancellationToken);
        if (!productExists) return NotFound();

        var versions = await db.LoanProductPolicyVersions.AsNoTracking()
            .Where(x => x.LoanProductId == id)
            .OrderByDescending(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken);
        return Ok(versions.Select(ToPolicyVersionResponse).ToList());
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.LoanProductManage)]
    public async Task<ActionResult<LoanProductResponse>> Create(
        CreateLoanProductRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!Enum.IsDefined(request.Type)) return BadRequest("Select a valid loan product type.");
        if (!LoanProductPolicyValidation.IsValid(
                request.AnnualRatePercent, request.InterestCalculationMethod,
                request.MinimumTermMonths, request.MaximumTermMonths,
                request.RepaymentFrequency, request.GracePeriodDays,
                request.ProcessingFeePercent, request.LateFeePercent))
        {
            return BadRequest("Loan policy values are invalid.");
        }
        if (request.LoanReceivableAccountId.HasValue &&
            !await HasEligibleReceivableAccountAsync(request.LoanReceivableAccountId.Value, cancellationToken))
        {
            return BadRequest("The loan receivable account must be an active, posting-enabled asset account in this organization.");
        }
        if (request.InterestIncomeAccountId.HasValue &&
            !await HasEligibleIncomeAccountAsync(request.InterestIncomeAccountId.Value, cancellationToken))
        {
            return BadRequest("The interest income account must be an active, posting-enabled income account in this organization.");
        }
        if (request.ProcessingFeeIncomeAccountId.HasValue &&
            !await HasEligibleIncomeAccountAsync(request.ProcessingFeeIncomeAccountId.Value, cancellationToken))
        {
            return BadRequest("The processing fee income account must be an active, posting-enabled income account in this organization.");
        }
        if (request.LateFeeIncomeAccountId.HasValue &&
            !await HasEligibleIncomeAccountAsync(request.LateFeeIncomeAccountId.Value, cancellationToken))
        {
            return BadRequest("The late fee income account must be an active, posting-enabled income account in this organization.");
        }
        if (request.WriteOffExpenseAccountId.HasValue &&
            !await HasEligibleExpenseAccountAsync(request.WriteOffExpenseAccountId.Value, cancellationToken))
        {
            return BadRequest("The write-off expense account must be an active, posting-enabled expense account in this organization.");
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

        var code = request.Code.Trim().ToUpperInvariant();
        if (code.Length is < 2 or > 30) return BadRequest("Product code must be between 2 and 30 characters.");

        var organizationId = organization.OrganizationId.Value;
        var currencyCode = await db.Organizations.AsNoTracking()
            .Where(x => x.Id == organizationId)
            .Select(x => x.CurrencyCode)
            .SingleOrDefaultAsync(cancellationToken);
        if (currencyCode is null) return NotFound("Organization not found.");

        if (await db.LoanProducts.AnyAsync(x => x.Code == code, cancellationToken))
        {
            return Conflict("A loan product with this code already exists in the organization.");
        }

        var product = new LoanProduct
        {
            OrganizationId = organizationId,
            Code = code,
            Name = request.Name.Trim(),
            Type = request.Type,
            CurrencyCode = currencyCode.ToUpperInvariant(),
            LoanReceivableAccountId = request.LoanReceivableAccountId,
            InterestIncomeAccountId = request.InterestIncomeAccountId,
            ProcessingFeeIncomeAccountId = request.ProcessingFeeIncomeAccountId,
            LateFeeIncomeAccountId = request.LateFeeIncomeAccountId,
            WriteOffExpenseAccountId = request.WriteOffExpenseAccountId,
            AnnualRatePercent = request.AnnualRatePercent,
            InterestCalculationMethod = request.InterestCalculationMethod,
            MinimumTermMonths = request.MinimumTermMonths,
            MaximumTermMonths = request.MaximumTermMonths,
            RepaymentFrequency = request.RepaymentFrequency,
            GracePeriodDays = request.GracePeriodDays,
            ProcessingFeePercent = request.ProcessingFeePercent,
            LateFeePercent = request.LateFeePercent,
            RequiresGuarantor = request.RequiresGuarantor,
            RequiresCollateral = request.RequiresCollateral
        };
        db.LoanProducts.Add(product);
        db.LoanProductPolicyVersions.Add(LoanProductPolicyVersion.FromProduct(product, effectiveFrom));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_loan_products_OrganizationId_Code"
            })
        {
            return Conflict("A loan product with this code already exists in the organization.");
        }

        return Ok(ToResponse(product));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCodes.LoanProductManage)]
    public async Task<ActionResult<LoanProductResponse>> Update(
        Guid id,
        UpdateLoanProductRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!Enum.IsDefined(request.Type)) return BadRequest("Select a valid loan product type.");
        if (!LoanProductPolicyValidation.IsValid(
                request.AnnualRatePercent, request.InterestCalculationMethod,
                request.MinimumTermMonths, request.MaximumTermMonths,
                request.RepaymentFrequency, request.GracePeriodDays,
                request.ProcessingFeePercent, request.LateFeePercent))
        {
            return BadRequest("Loan policy values are invalid.");
        }
        if (request.LoanReceivableAccountId.HasValue &&
            !await HasEligibleReceivableAccountAsync(request.LoanReceivableAccountId.Value, cancellationToken))
        {
            return BadRequest("The loan receivable account must be an active, posting-enabled asset account in this organization.");
        }
        if (request.InterestIncomeAccountId.HasValue &&
            !await HasEligibleIncomeAccountAsync(request.InterestIncomeAccountId.Value, cancellationToken))
        {
            return BadRequest("The interest income account must be an active, posting-enabled income account in this organization.");
        }
        if (request.ProcessingFeeIncomeAccountId.HasValue &&
            !await HasEligibleIncomeAccountAsync(request.ProcessingFeeIncomeAccountId.Value, cancellationToken))
        {
            return BadRequest("The processing fee income account must be an active, posting-enabled income account in this organization.");
        }
        if (request.LateFeeIncomeAccountId.HasValue &&
            !await HasEligibleIncomeAccountAsync(request.LateFeeIncomeAccountId.Value, cancellationToken))
        {
            return BadRequest("The late fee income account must be an active, posting-enabled income account in this organization.");
        }
        if (request.WriteOffExpenseAccountId.HasValue &&
            !await HasEligibleExpenseAccountAsync(request.WriteOffExpenseAccountId.Value, cancellationToken))
        {
            return BadRequest("The write-off expense account must be an active, posting-enabled expense account in this organization.");
        }
        if (request.Name.Trim().Length is < 2 or > 120)
        {
            return BadRequest("Product name must be between 2 and 120 characters.");
        }

        var product = await db.LoanProducts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (product is null) return NotFound();

        var latestVersion = await db.LoanProductPolicyVersions
            .Where(x => x.LoanProductId == id)
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);

        product.Name = request.Name.Trim();
        product.Type = request.Type;
        product.LoanReceivableAccountId = request.LoanReceivableAccountId;
        product.InterestIncomeAccountId = request.InterestIncomeAccountId;
        product.ProcessingFeeIncomeAccountId = request.ProcessingFeeIncomeAccountId;
        product.LateFeeIncomeAccountId = request.LateFeeIncomeAccountId;
        product.WriteOffExpenseAccountId = request.WriteOffExpenseAccountId;
        product.AnnualRatePercent = request.AnnualRatePercent;
        product.InterestCalculationMethod = request.InterestCalculationMethod;
        product.MinimumTermMonths = request.MinimumTermMonths;
        product.MaximumTermMonths = request.MaximumTermMonths;
        product.RepaymentFrequency = request.RepaymentFrequency;
        product.GracePeriodDays = request.GracePeriodDays;
        product.ProcessingFeePercent = request.ProcessingFeePercent;
        product.LateFeePercent = request.LateFeePercent;
        product.RequiresGuarantor = request.RequiresGuarantor;
        product.RequiresCollateral = request.RequiresCollateral;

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

            db.LoanProductPolicyVersions.Add(LoanProductPolicyVersion.FromProduct(product, effectiveFrom));
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(product));
    }

    [HttpPatch("{id:guid}/active")]
    [Authorize(Policy = PermissionCodes.LoanProductManage)]
    public async Task<ActionResult<LoanProductResponse>> SetActive(
        Guid id,
        SetLoanProductActiveRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var product = await db.LoanProducts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (product is null) return NotFound();

        product.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(product));
    }

    private async Task<bool> HasEligibleReceivableAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        await db.ChartOfAccounts.AnyAsync(
            account => account.Id == accountId &&
                       account.AccountType == ChartAccountType.Asset &&
                       account.IsActive &&
                       account.AllowDirectPosting,
            cancellationToken);

    private async Task<bool> HasEligibleIncomeAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        await db.ChartOfAccounts.AnyAsync(
            account => account.Id == accountId &&
                       account.AccountType == ChartAccountType.Income &&
                       account.IsActive &&
                       account.AllowDirectPosting,
            cancellationToken);

    private async Task<bool> HasEligibleExpenseAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        await db.ChartOfAccounts.AnyAsync(
            account => account.Id == accountId &&
                       account.AccountType == ChartAccountType.Expense &&
                       account.IsActive &&
                       account.AllowDirectPosting,
            cancellationToken);

    private static LoanProductResponse ToResponse(LoanProduct product) => new(
        product.Id,
        product.Code,
        product.Name,
        product.Type,
        product.CurrencyCode,
        product.LoanReceivableAccountId,
        product.InterestIncomeAccountId,
        product.ProcessingFeeIncomeAccountId,
        product.LateFeeIncomeAccountId,
        product.WriteOffExpenseAccountId,
        product.IsActive,
        product.AnnualRatePercent,
        product.InterestCalculationMethod,
        product.MinimumTermMonths,
        product.MaximumTermMonths,
        product.RepaymentFrequency,
        product.GracePeriodDays,
        product.ProcessingFeePercent,
        product.LateFeePercent,
        product.RequiresGuarantor,
        product.RequiresCollateral,
        product.CreatedAt);

    private static LoanProductPolicyVersionResponse ToPolicyVersionResponse(LoanProductPolicyVersion version) => new(
        version.Id,
        version.LoanProductId,
        version.AnnualRatePercent,
        version.InterestCalculationMethod,
        version.MinimumTermMonths,
        version.MaximumTermMonths,
        version.RepaymentFrequency,
        version.GracePeriodDays,
        version.ProcessingFeePercent,
        version.LateFeePercent,
        version.RequiresGuarantor,
        version.RequiresCollateral,
        version.EffectiveFrom,
        version.EffectiveTo,
        version.CreatedAt,
        version.CreatedById);
}
