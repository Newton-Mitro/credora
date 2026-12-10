using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Shares;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/share-products")]
public sealed class ShareProductsController(CredoraDbContext db, IOrganizationContext organization) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.ShareProductAccess)]
    public async Task<ActionResult<IReadOnlyList<ShareProductResponse>>> GetAll(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var products = await db.ShareProducts.AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return Ok(products.Select(ToResponse).ToList());
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.ShareProductAccess)]
    public async Task<ActionResult<PagedResponse<ShareProductResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.ShareProducts.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var products = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<ShareProductResponse>(
            products.Select(ToResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionCodes.ShareProductAccess)]
    public async Task<ActionResult<ShareProductResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var product = await db.ShareProducts.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return product is null ? NotFound() : Ok(ToResponse(product));
    }

    [HttpGet("{id:guid}/policy-history")]
    [Authorize(Policy = PermissionCodes.ShareProductAccess)]
    public async Task<ActionResult<IReadOnlyList<ShareProductPolicyVersionResponse>>> GetPolicyHistory(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var productExists = await db.ShareProducts.AnyAsync(x => x.Id == id, cancellationToken);
        if (!productExists) return NotFound();

        var versions = await db.ShareProductPolicyVersions.AsNoTracking()
            .Where(x => x.ShareProductId == id)
            .OrderByDescending(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken);
        return Ok(versions.Select(ToPolicyVersionResponse).ToList());
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.ShareProductManage)]
    public async Task<ActionResult<ShareProductResponse>> Create(
        CreateShareProductRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!IsValidProduct(request.Name, request.ShareClass, request.UnitValue))
        {
            return BadRequest("Enter a product name and share class, and a positive unit value with at most four decimal places.");
        }
        if (!ShareProductPolicyValidation.IsValid(
                request.MinimumSubscriptionUnits, request.MaximumSubscriptionUnits,
                request.MinimumHoldingPeriodDays, request.DividendMethod, request.DividendRatePercent))
        {
            return BadRequest("Share policy values are invalid.");
        }
        var now = DateTimeOffset.UtcNow;
        var effectiveFrom = request.PolicyEffectiveFrom ?? now;
        if (effectiveFrom < now)
        {
            return BadRequest("Policy effective time must be now or in the future.");
        }

        var organizationId = organization.OrganizationId.Value;
        var currencyCode = await db.Organizations.AsNoTracking()
            .Where(x => x.Id == organizationId)
            .Select(x => x.CurrencyCode)
            .SingleOrDefaultAsync(cancellationToken);
        if (currencyCode is null) return NotFound("Organization not found.");

        var code = request.Code.Trim().ToUpperInvariant();
        if (code.Length is < 2 or > 30) return BadRequest("Product code must be between 2 and 30 characters.");
        if (await db.ShareProducts.AnyAsync(x => x.Code == code, cancellationToken))
        {
            return Conflict("A share product with this code already exists in the organization.");
        }

        var product = new ShareProduct
        {
            OrganizationId = organizationId,
            Code = code,
            Name = request.Name.Trim(),
            ShareClass = request.ShareClass.Trim(),
            UnitValue = request.UnitValue,
            CurrencyCode = currencyCode.ToUpperInvariant(),
            MinimumSubscriptionUnits = request.MinimumSubscriptionUnits,
            MaximumSubscriptionUnits = request.MaximumSubscriptionUnits,
            TransferAllowed = request.TransferAllowed,
            RedemptionAllowed = request.RedemptionAllowed,
            MinimumHoldingPeriodDays = request.MinimumHoldingPeriodDays,
            DividendMethod = request.DividendMethod,
            DividendRatePercent = request.DividendRatePercent
        };

        db.ShareProducts.Add(product);
        db.ShareProductPolicyVersions.Add(
            ShareProductPolicyVersion.FromProduct(product, effectiveFrom));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_share_products_OrganizationId_Code"
            })
        {
            return Conflict("A share product with this code already exists in the organization.");
        }

        return Ok(ToResponse(product));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCodes.ShareProductManage)]
    public async Task<ActionResult<ShareProductResponse>> Update(
        Guid id,
        UpdateShareProductRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!IsValidProduct(request.Name, request.ShareClass, request.UnitValue))
        {
            return BadRequest("Enter a product name and share class, and a positive unit value with at most four decimal places.");
        }
        if (!ShareProductPolicyValidation.IsValid(
                request.MinimumSubscriptionUnits, request.MaximumSubscriptionUnits,
                request.MinimumHoldingPeriodDays, request.DividendMethod, request.DividendRatePercent))
        {
            return BadRequest("Share policy values are invalid.");
        }

        var product = await db.ShareProducts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (product is null) return NotFound();

        var latestVersion = await db.ShareProductPolicyVersions
            .Where(x => x.ShareProductId == id)
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);

        product.Name = request.Name.Trim();
        product.ShareClass = request.ShareClass.Trim();
        product.UnitValue = request.UnitValue;
        product.MinimumSubscriptionUnits = request.MinimumSubscriptionUnits;
        product.MaximumSubscriptionUnits = request.MaximumSubscriptionUnits;
        product.TransferAllowed = request.TransferAllowed;
        product.RedemptionAllowed = request.RedemptionAllowed;
        product.MinimumHoldingPeriodDays = request.MinimumHoldingPeriodDays;
        product.DividendMethod = request.DividendMethod;
        product.DividendRatePercent = request.DividendRatePercent;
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

            db.ShareProductPolicyVersions.Add(
                ShareProductPolicyVersion.FromProduct(product, effectiveFrom));
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(product));
    }

    [HttpPatch("{id:guid}/active")]
    [Authorize(Policy = PermissionCodes.ShareProductManage)]
    public async Task<ActionResult<ShareProductResponse>> SetActive(
        Guid id,
        SetShareProductActiveRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var product = await db.ShareProducts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (product is null) return NotFound();

        product.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(product));
    }

    private static ShareProductResponse ToResponse(ShareProduct product) => new(
        product.Id,
        product.Code,
        product.Name,
        product.ShareClass,
        product.UnitValue,
        product.CurrencyCode,
        product.IsActive,
        product.MinimumSubscriptionUnits,
        product.MaximumSubscriptionUnits,
        product.TransferAllowed,
        product.RedemptionAllowed,
        product.MinimumHoldingPeriodDays,
        product.DividendMethod,
        product.DividendRatePercent,
        product.CreatedAt);

    private static ShareProductPolicyVersionResponse ToPolicyVersionResponse(
        ShareProductPolicyVersion version) => new(
        version.Id,
        version.ShareProductId,
        version.ShareClass,
        version.UnitValue,
        version.MinimumSubscriptionUnits,
        version.MaximumSubscriptionUnits,
        version.TransferAllowed,
        version.RedemptionAllowed,
        version.MinimumHoldingPeriodDays,
        version.DividendMethod,
        version.DividendRatePercent,
        version.EffectiveFrom,
        version.EffectiveTo,
        version.CreatedAt,
        version.CreatedById);

    private static bool IsValidProduct(string name, string shareClass, decimal unitValue) =>
        name.Trim().Length is >= 2 and <= 120 &&
        shareClass.Trim().Length is >= 2 and <= 50 &&
        unitValue > 0 &&
        unitValue <= 99_999_999_999_999.9999m &&
        decimal.Round(unitValue, 4) == unitValue;
}
