using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/accounting/chart-of-accounts")]
public sealed class ChartOfAccountsController(
    CredoraDbContext db,
    IOrganizationContext organization) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.ChartOfAccountsAccess)]
    public async Task<ActionResult<IReadOnlyList<ChartOfAccountResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var accounts = await db.ChartOfAccounts.AsNoTracking()
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        var accountNames = accounts.ToDictionary(x => x.Id, x => x.Name);

        return Ok(accounts.Select(account => ToResponse(account, accountNames)).ToList());
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.ChartOfAccountsManage)]
    public async Task<ActionResult<ChartOfAccountResponse>> Create(
        CreateChartOfAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!IsValidCode(request.Code)) return BadRequest("Account code must be between 2 and 30 characters.");
        if (!IsValidName(request.Name)) return BadRequest("Account name must be between 2 and 150 characters.");
        if (!Enum.IsDefined(request.AccountType) || !Enum.IsDefined(request.NormalBalance))
        {
            return BadRequest("Account type or normal balance is invalid.");
        }

        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.ChartOfAccounts.AnyAsync(x => x.Code == code, cancellationToken))
        {
            return Conflict("An account with this code already exists in the organization.");
        }

        var parentError = await ValidateParentAsync(
            request.ParentAccountId,
            request.AccountType,
            null,
            cancellationToken);
        if (parentError is not null) return BadRequest(parentError);

        var account = new ChartOfAccount
        {
            OrganizationId = organization.OrganizationId.Value,
            Code = code,
            Name = request.Name.Trim(),
            AccountType = request.AccountType,
            NormalBalance = request.NormalBalance,
            ParentAccountId = request.ParentAccountId,
            AllowDirectPosting = request.AllowDirectPosting
        };
        db.ChartOfAccounts.Add(account);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_chart_of_accounts_OrganizationId_Code"
            })
        {
            return Conflict("An account with this code already exists in the organization.");
        }

        var parentNames = await GetParentNamesAsync(account.ParentAccountId, cancellationToken);
        return Ok(ToResponse(account, parentNames));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCodes.ChartOfAccountsManage)]
    public async Task<ActionResult<ChartOfAccountResponse>> Update(
        Guid id,
        UpdateChartOfAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!IsValidName(request.Name)) return BadRequest("Account name must be between 2 and 150 characters.");
        if (!Enum.IsDefined(request.AccountType) || !Enum.IsDefined(request.NormalBalance))
        {
            return BadRequest("Account type or normal balance is invalid.");
        }

        var account = await db.ChartOfAccounts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (account is null) return NotFound();

        var parentError = await ValidateParentAsync(
            request.ParentAccountId,
            request.AccountType,
            id,
            cancellationToken);
        if (parentError is not null) return BadRequest(parentError);

        if (await db.ChartOfAccounts.AnyAsync(
                x => x.ParentAccountId == id && x.AccountType != request.AccountType,
                cancellationToken))
        {
            return BadRequest("Account type must match its child accounts.");
        }

        if (!request.IsActive && await db.ChartOfAccounts.AnyAsync(
                x => x.ParentAccountId == id && x.IsActive,
                cancellationToken))
        {
            return BadRequest("Deactivate active child accounts before deactivating this account.");
        }

        account.Name = request.Name.Trim();
        account.AccountType = request.AccountType;
        account.NormalBalance = request.NormalBalance;
        account.ParentAccountId = request.ParentAccountId;
        account.AllowDirectPosting = request.AllowDirectPosting;
        account.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);

        var parentNames = await GetParentNamesAsync(account.ParentAccountId, cancellationToken);
        return Ok(ToResponse(account, parentNames));
    }

    private async Task<string?> ValidateParentAsync(
        Guid? parentAccountId,
        ChartAccountType accountType,
        Guid? currentAccountId,
        CancellationToken cancellationToken)
    {
        if (!parentAccountId.HasValue) return null;
        if (parentAccountId == currentAccountId)
        {
            return "An account cannot be its own parent.";
        }

        var parent = await db.ChartOfAccounts.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == parentAccountId.Value, cancellationToken);
        if (parent is null || !parent.IsActive)
        {
            return "Select an active parent account in this organization.";
        }
        if (parent.AccountType != accountType)
        {
            return "Parent and child accounts must use the same account type.";
        }

        if (currentAccountId.HasValue &&
            await WouldCreateCycleAsync(currentAccountId.Value, parentAccountId.Value, cancellationToken))
        {
            return "An account cannot be moved beneath one of its descendants.";
        }

        return null;
    }

    private async Task<bool> WouldCreateCycleAsync(
        Guid accountId,
        Guid parentAccountId,
        CancellationToken cancellationToken)
    {
        var parentById = await db.ChartOfAccounts.AsNoTracking()
            .Select(x => new { x.Id, x.ParentAccountId })
            .ToDictionaryAsync(x => x.Id, x => x.ParentAccountId, cancellationToken);
        var visited = new HashSet<Guid>();
        Guid? currentId = parentAccountId;

        while (currentId.HasValue)
        {
            if (currentId.Value == accountId || !visited.Add(currentId.Value)) return true;
            if (!parentById.TryGetValue(currentId.Value, out currentId)) return true;
        }

        return false;
    }

    private async Task<Dictionary<Guid, string>> GetParentNamesAsync(
        Guid? parentAccountId,
        CancellationToken cancellationToken)
    {
        if (!parentAccountId.HasValue) return [];
        return await db.ChartOfAccounts.AsNoTracking()
            .Where(x => x.Id == parentAccountId.Value)
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
    }

    private static bool IsValidCode(string code) =>
        !string.IsNullOrWhiteSpace(code) && code.Trim().Length is >= 2 and <= 30;

    private static bool IsValidName(string name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length is >= 2 and <= 150;

    private static ChartOfAccountResponse ToResponse(
        ChartOfAccount account,
        IReadOnlyDictionary<Guid, string> accountNames) =>
        new(
            account.Id,
            account.Code,
            account.Name,
            account.AccountType,
            account.NormalBalance,
            account.ParentAccountId,
            account.ParentAccountId.HasValue && accountNames.TryGetValue(account.ParentAccountId.Value, out var name)
                ? name
                : null,
            account.AllowDirectPosting,
            account.IsActive);
}
