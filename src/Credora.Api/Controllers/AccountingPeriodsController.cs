using System.Data;
using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/accounting/periods")]
public sealed class AccountingPeriodsController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.AccountingPeriodsAccess)]
    public async Task<ActionResult<PagedResponse<AccountingPeriodResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.AccountingPeriods.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var periods = await query
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.Code)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<AccountingPeriodResponse>(
            periods.Select(ToResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.AccountingPeriodsManage)]
    public async Task<ActionResult<AccountingPeriodResponse>> Create(
        CreateAccountingPeriodRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (string.IsNullOrWhiteSpace(request.Code) || request.Code.Trim().Length is < 2 or > 30)
        {
            return BadRequest("Period code must be between 2 and 30 characters.");
        }
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length is < 2 or > 150)
        {
            return BadRequest("Period name must be between 2 and 150 characters.");
        }
        if (request.StartDate == default || request.EndDate == default || request.EndDate < request.StartDate)
        {
            return BadRequest("Enter a valid period start and end date.");
        }

        var code = request.Code.Trim().ToUpperInvariant();
        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            if (await db.AccountingPeriods.AnyAsync(x => x.Code == code, cancellationToken))
            {
                return Conflict("An accounting period with this code already exists in the organization.");
            }
            if (await HasOverlappingPeriodAsync(
                    request.StartDate,
                    request.EndDate,
                    null,
                    cancellationToken))
            {
                return Conflict("Accounting periods in an organization cannot overlap.");
            }

            var period = new AccountingPeriod
            {
                OrganizationId = organization.OrganizationId.Value,
                Code = code,
                Name = request.Name.Trim(),
                StartDate = request.StartDate,
                EndDate = request.EndDate
            };
            db.AccountingPeriods.Add(period);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(ToResponse(period));
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_accounting_periods_OrganizationId_Code"
            })
        {
            return Conflict("An accounting period with this code already exists in the organization.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("Another accounting period was created concurrently. Review the date range and try again.");
        }
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = PermissionCodes.AccountingPeriodsClose)]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var period = await db.AccountingPeriods.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (period is null) return NotFound();
            if (period.IsClosed) return Conflict("This accounting period is already closed.");
            if (period.CreatedById == actor.UserId.Value)
            {
                return Conflict("The staff member who created the period cannot close it.");
            }
            if (await db.JournalVouchers.AnyAsync(
                    x => x.Status == JournalVoucherStatus.Draft &&
                         x.TransactionDate >= period.StartDate &&
                         x.TransactionDate <= period.EndDate,
                    cancellationToken))
            {
                return Conflict("Discard or move all draft vouchers in this period before closing it.");
            }

            period.IsClosed = true;
            period.ClosedAt = DateTimeOffset.UtcNow;
            period.ClosedById = actor.UserId.Value;
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return NoContent();
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The accounting period changed concurrently. Refresh and try again.");
        }
    }

    private async Task<bool> HasOverlappingPeriodAsync(
        DateOnly startDate,
        DateOnly endDate,
        Guid? excludedId,
        CancellationToken cancellationToken) =>
        await db.AccountingPeriods.AnyAsync(
            period =>
                period.Id != excludedId &&
                period.StartDate <= endDate &&
                period.EndDate >= startDate,
            cancellationToken);

    private Task<IDbContextTransaction?> BeginSerializableTransactionAsync(
        CancellationToken cancellationToken) =>
        db.Database.IsRelational()
            ? BeginTransactionAsync(cancellationToken)
            : Task.FromResult<IDbContextTransaction?>(null);

    private async Task<IDbContextTransaction?> BeginTransactionAsync(CancellationToken cancellationToken) =>
        await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

    private static bool IsSerializationFailure(Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } ||
        exception is DbUpdateException
        {
            InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
        };

    private static AccountingPeriodResponse ToResponse(AccountingPeriod period) =>
        new(
            period.Id,
            period.Code,
            period.Name,
            period.StartDate,
            period.EndDate,
            period.IsClosed,
            period.ClosedAt,
            period.ClosedById,
            period.CreatedById);
}
