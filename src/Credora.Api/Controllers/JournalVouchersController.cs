using System.Data;
using System.Globalization;
using Credora.Api.Authorization;
using Credora.Api.Branches;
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
[Route("api/v1/accounting/journal-vouchers")]
public sealed class JournalVouchersController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    private const int MaximumLines = 100;
    private const decimal MaximumLineAmount = 99999999999999.9999m;

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.JournalVouchersAccess)]
    public async Task<ActionResult<PagedResponse<JournalVoucherResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.JournalVouchers.AsNoTracking()
            .Include(x => x.Lines)
            .ThenInclude(x => x.ChartOfAccount)
            .Include(x => x.Posting)
            .ThenInclude(x => x!.ReversalVouchers)
            .Include(x => x.ReversalOfPosting);
        var totalCount = await query.CountAsync(cancellationToken);
        var vouchers = await query
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<JournalVoucherResponse>(
            vouchers.Select(ToResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionCodes.JournalVouchersAccess)]
    public async Task<ActionResult<JournalVoucherResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var voucher = await db.JournalVouchers.AsNoTracking()
            .Include(x => x.Lines)
            .ThenInclude(x => x.ChartOfAccount)
            .Include(x => x.Posting)
            .ThenInclude(x => x!.ReversalVouchers)
            .Include(x => x.ReversalOfPosting)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return voucher is null ? NotFound() : Ok(ToResponse(voucher));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.JournalVouchersManageAccess)]
    public async Task<ActionResult<JournalVoucherResponse>> Create(
        CreateJournalVoucherRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!OrganizationBranchAssignment.CanSelect(request.BranchId, actor.AssignedBranchId, User))
            return Forbid();
        var branchId = OrganizationBranchAssignment.ForCreate(request.BranchId, actor.AssignedBranchId);
        if (!await OrganizationBranchValidator.IsValidAsync(db, branchId, cancellationToken))
        {
            return BadRequest("The selected branch was not found in the active organization.");
        }
        var validationError = ValidateRequest(
            request.TransactionDate,
            request.Description,
            request.Reference,
            request.Lines);
        if (validationError is not null) return BadRequest(validationError);

        var lineValidationError = await ValidateLinesAsync(request.Lines, cancellationToken);
        if (lineValidationError is not null) return BadRequest(lineValidationError);

        var organizationId = organization.OrganizationId.Value;
        var currencyCode = await db.Organizations.AsNoTracking()
            .Where(x => x.Id == organizationId)
            .Select(x => x.CurrencyCode)
            .SingleOrDefaultAsync(cancellationToken);
        if (currencyCode is null) return NotFound("Organization not found.");

        var voucher = new JournalVoucher
        {
            OrganizationId = organizationId,
            BranchId = branchId,
            TransactionDate = request.TransactionDate,
            Description = request.Description.Trim(),
            Reference = NormalizeOptional(request.Reference),
            CurrencyCode = currencyCode.ToUpperInvariant(),
            Status = JournalVoucherStatus.Draft,
            Lines = request.Lines.Select(line => ToLine(organizationId, line)).ToList()
        };
        db.JournalVouchers.Add(voucher);
        await db.SaveChangesAsync(cancellationToken);
        await LoadLinesWithAccountsAsync(voucher, cancellationToken);

        return Ok(ToResponse(voucher));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCodes.JournalVouchersManageAccess)]
    public async Task<ActionResult<JournalVoucherResponse>> Update(
        Guid id,
        UpdateJournalVoucherRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var voucher = await db.JournalVouchers
            .Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (voucher is null) return NotFound();
        if (!OrganizationBranchAssignment.CanSelect(
                request.BranchId,
                actor.AssignedBranchId,
                User,
                voucher.BranchId))
            return Forbid();
        if (voucher.Status != JournalVoucherStatus.Draft)
        {
            return Conflict("Only draft journal vouchers can be changed.");
        }
        if (voucher.ReversalOfPostingId.HasValue)
        {
            return Conflict("A reversal draft is an exact copy of the original posting and cannot be edited.");
        }
        var branchId = OrganizationBranchAssignment.ForUpdate(
            request.BranchId,
            voucher.BranchId,
            actor.AssignedBranchId);
        if (!await OrganizationBranchValidator.IsValidAsync(db, branchId, cancellationToken))
        {
            return BadRequest("The selected branch was not found in the active organization.");
        }

        var validationError = ValidateRequest(
            request.TransactionDate,
            request.Description,
            request.Reference,
            request.Lines);
        if (validationError is not null) return BadRequest(validationError);

        var lineValidationError = await ValidateLinesAsync(request.Lines, cancellationToken);
        if (lineValidationError is not null) return BadRequest(lineValidationError);

        var existingLines = voucher.Lines.ToList();
        var retainedLineCount = Math.Min(existingLines.Count, request.Lines.Count);
        for (var index = 0; index < retainedLineCount; index++)
        {
            UpdateLine(existingLines[index], request.Lines[index]);
        }
        foreach (var removedLine in existingLines.Skip(retainedLineCount))
        {
            db.JournalVoucherLines.Remove(removedLine);
            voucher.Lines.Remove(removedLine);
        }
        foreach (var addedLine in request.Lines.Skip(retainedLineCount))
        {
            voucher.Lines.Add(ToLine(voucher.OrganizationId, addedLine));
        }

        voucher.TransactionDate = request.TransactionDate;
        voucher.Description = request.Description.Trim();
        voucher.Reference = NormalizeOptional(request.Reference);
        voucher.BranchId = branchId;

        await db.SaveChangesAsync(cancellationToken);
        await LoadLinesWithAccountsAsync(voucher, cancellationToken);
        return Ok(ToResponse(voucher));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PermissionCodes.JournalVouchersManageAccess)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var voucher = await db.JournalVouchers.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (voucher is null) return NotFound();
        if (voucher.Status != JournalVoucherStatus.Draft)
        {
            return Conflict("Only draft journal vouchers can be discarded.");
        }

        db.JournalVouchers.Remove(voucher);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reversal")]
    [Authorize(Policy = PermissionCodes.JournalVouchersManageAccess)]
    public async Task<ActionResult<JournalVoucherResponse>> CreateReversal(
        Guid id,
        CreateJournalVoucherReversalRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.TransactionDate == default)
        {
            return BadRequest("A reversal transaction date is required.");
        }
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
        {
            return BadRequest("A reversal reason is required and must be at most 500 characters.");
        }

        var original = await db.JournalVouchers
            .Include(x => x.Posting)
            .ThenInclude(x => x!.Entries)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (original is null) return NotFound();
        if (original.Status != JournalVoucherStatus.Posted || original.Posting is null)
        {
            return Conflict("Only a posted journal voucher can be reversed.");
        }
        if (original.ReversalOfPostingId.HasValue)
        {
            return Conflict("A reversal voucher cannot itself be reversed.");
        }
        if (await db.JournalVouchers.AnyAsync(
                x => x.ReversalOfPostingId == original.Posting.Id,
                cancellationToken))
        {
            return Conflict("A reversal has already been requested for this voucher.");
        }
        if (original.Posting.Entries.Count < 2)
        {
            return Conflict("The original posting has no complete ledger entry snapshot.");
        }

        var reversal = new JournalVoucher
        {
            OrganizationId = original.OrganizationId,
            BranchId = original.Posting.BranchId ?? original.BranchId,
            TransactionDate = request.TransactionDate,
            Description = $"Reversal of voucher {original.Id:N}",
            Reference = original.Reference,
            CurrencyCode = original.CurrencyCode,
            Status = JournalVoucherStatus.Draft,
            ReversalOfPostingId = original.Posting.Id,
            ReversalReason = request.Reason.Trim(),
            ReversalOfPosting = original.Posting,
            Lines = original.Posting.Entries.Select(entry => new JournalVoucherLine
            {
                OrganizationId = original.OrganizationId,
                ChartOfAccountId = entry.ChartOfAccountId,
                Side = entry.Side == JournalEntrySide.Debit
                    ? JournalEntrySide.Credit
                    : JournalEntrySide.Debit,
                Amount = entry.Amount,
                Description = entry.Description
            }).ToList()
        };
        db.JournalVouchers.Add(reversal);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_journal_vouchers_OrganizationId_ReversalOfPostingId"
            })
        {
            return Conflict("A reversal has already been requested for this voucher.");
        }

        await LoadLinesWithAccountsAsync(reversal, cancellationToken);
        return Ok(ToResponse(reversal));
    }

    [HttpPost("{id:guid}/post")]
    [Authorize(Policy = PermissionCodes.JournalVouchersPostAccess)]
    public async Task<ActionResult<JournalVoucherResponse>> Post(
        Guid id,
        PostJournalVoucherRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (!await OrganizationBranchValidator.IsValidAsync(db, request.BranchId, cancellationToken))
        {
            return BadRequest("The selected branch was not found in the active organization.");
        }
        if (request.PostingDate == default || request.IdempotencyKey == Guid.Empty)
        {
            return BadRequest("A posting date and unique posting request key are required.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var voucher = await db.JournalVouchers
                .Include(x => x.Lines)
                .ThenInclude(x => x.ChartOfAccount)
                .Include(x => x.Posting)
                .Include(x => x.ReversalOfPosting)
                .ThenInclude(x => x!.Entries)
                .Include(x => x.ReversalOfPosting)
                .ThenInclude(x => x!.ReversalVouchers)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (voucher is null) return NotFound();
            if (!OrganizationBranchAssignment.CanSelect(
                    request.BranchId,
                    actor.AssignedBranchId,
                    User,
                    voucher.BranchId))
            {
                return Forbid();
            }
            var branchId = request.BranchId ?? voucher.BranchId ?? actor.AssignedBranchId;
            if (!await OrganizationBranchValidator.IsValidAsync(db, branchId, cancellationToken))
            {
                return BadRequest("The selected branch was not found in the active organization.");
            }

            if (voucher.Status == JournalVoucherStatus.Posted)
            {
                var existingPosting = voucher.Posting;
                return existingPosting is not null &&
                       existingPosting.IdempotencyKey == request.IdempotencyKey &&
                       existingPosting.PostingDate == request.PostingDate &&
                       existingPosting.PostedById == actor.UserId.Value
                    ? Ok(ToResponse(voucher))
                    : Conflict("Only a draft journal voucher can be posted.");
            }

            if (voucher.CreatedById is null || voucher.CreatedById == actor.UserId.Value)
            {
                return Conflict("The staff member who created the voucher cannot post it.");
            }
            if (voucher.ReversalOfPostingId is Guid sourcePostingId)
            {
                if (voucher.ReversalOfPosting is null ||
                    voucher.ReversalOfPosting.Entries.Count < 2 ||
                    voucher.ReversalOfPosting.ReversalVouchers.Any(x => x.Id != voucher.Id) ||
                    !IsExactReversal(voucher, voucher.ReversalOfPosting))
                {
                    return Conflict("The reversal draft no longer matches its original posting.");
                }
                if (await db.JournalVouchers.AnyAsync(
                        x => x.ReversalOfPostingId == sourcePostingId && x.Id != voucher.Id,
                        cancellationToken))
                {
                    return Conflict("Another reversal has already been requested for this voucher.");
                }
            }
            if (await db.JournalPostings.AnyAsync(
                    posting => posting.IdempotencyKey == request.IdempotencyKey,
                    cancellationToken))
            {
                return Conflict("This posting request key has already been used.");
            }

            var hasOpenPeriod = await db.AccountingPeriods.AnyAsync(
                period => !period.IsClosed &&
                          period.StartDate <= request.PostingDate &&
                          period.EndDate >= request.PostingDate,
                cancellationToken);
            if (!hasOpenPeriod)
            {
                return Conflict("The posting date must fall within an open accounting period.");
            }

            if (voucher.Lines.Count < 2 ||
                voucher.Lines.Sum(line => line.Amount * (line.Side == JournalEntrySide.Debit ? 1 : -1)) != 0 ||
                voucher.Lines.Where(line => line.Side == JournalEntrySide.Debit).Sum(line => line.Amount) <= 0)
            {
                return Conflict("Only a balanced voucher with positive debit and credit totals can be posted.");
            }

            if (!voucher.ReversalOfPostingId.HasValue)
            {
                var accountIds = voucher.Lines.Select(line => line.ChartOfAccountId).Distinct().ToArray();
                var eligibleAccounts = await db.ChartOfAccounts.CountAsync(
                    account => accountIds.Contains(account.Id) && account.IsActive && account.AllowDirectPosting,
                    cancellationToken);
                if (eligibleAccounts != accountIds.Length)
                {
                    return Conflict("Every voucher line must still use an active, posting-enabled account.");
                }
            }

            var posting = new JournalPosting
            {
                OrganizationId = voucher.OrganizationId,
                BranchId = branchId,
                JournalVoucherId = voucher.Id,
                PostingDate = request.PostingDate,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = request.IdempotencyKey,
                Entries = voucher.Lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = voucher.OrganizationId,
                    BranchId = branchId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };

            voucher.Status = JournalVoucherStatus.Posted;
            voucher.Posting = posting;
            db.JournalPostings.Add(posting);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(ToResponse(voucher));
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_journal_postings_OrganizationId_IdempotencyKey"
            })
        {
            return Conflict("This posting request key has already been used.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_journal_postings_OrganizationId_JournalVoucherId"
            })
        {
            return Conflict("This journal voucher has already been posted.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_journal_postings_JournalVoucherId_OrganizationId"
            })
        {
            return Conflict("This journal voucher has already been posted.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The voucher or accounting period changed concurrently. Refresh and try again.");
        }
    }

    private async Task<IDbContextTransaction?> BeginSerializableTransactionAsync(
        CancellationToken cancellationToken)
    {
        if (!db.Database.IsRelational()) return null;
        return await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
    }

    private static bool IsSerializationFailure(Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } ||
        exception is DbUpdateException
        {
            InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
        };

    private async Task<string?> ValidateLinesAsync(
        IReadOnlyList<JournalVoucherLineRequest>? lines,
        CancellationToken cancellationToken)
    {
        if (lines is null || lines.Count is < 2 or > MaximumLines)
        {
            return $"A journal voucher must contain between 2 and {MaximumLines} lines.";
        }
        var debits = 0m;
        var credits = 0m;
        foreach (var line in lines)
        {
            if (line.ChartOfAccountId == Guid.Empty ||
                !Enum.IsDefined(line.Side) ||
                line.Description is { } description && description.Trim().Length > 150 ||
                !TryParseAmount(line.Amount, out var amount))
            {
                return "Each line requires a valid account, debit or credit side, and a positive amount with at most four decimal places.";
            }

            if (line.Side == JournalEntrySide.Debit) debits += amount;
            else credits += amount;
        }

        if (debits != credits) return "Journal voucher debits and credits must balance exactly.";

        var accountIds = lines.Select(x => x.ChartOfAccountId).Distinct().ToArray();
        var eligibleAccountCount = await db.ChartOfAccounts.CountAsync(
            account => accountIds.Contains(account.Id) && account.IsActive && account.AllowDirectPosting,
            cancellationToken);
        return eligibleAccountCount == accountIds.Length
            ? null
            : "Every line must use an active, posting-enabled account in the active organization.";
    }

    private static string? ValidateRequest(
        DateOnly transactionDate,
        string description,
        string? reference,
        IReadOnlyList<JournalVoucherLineRequest>? lines)
    {
        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > 300)
        {
            return "Voucher description is required and must be at most 300 characters.";
        }
        if (transactionDate == default)
        {
            return "Transaction date is required.";
        }
        if (reference?.Trim().Length > 100)
        {
            return "Reference must be at most 100 characters.";
        }
        return lines is null ? "Journal voucher lines are required." : null;
    }

    private static JournalVoucherLine ToLine(Guid organizationId, JournalVoucherLineRequest request) =>
        new()
        {
            OrganizationId = organizationId,
            ChartOfAccountId = request.ChartOfAccountId,
            Side = request.Side,
            Amount = decimal.Parse(
                request.Amount.Trim(),
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture),
            Description = NormalizeOptional(request.Description)
        };

    private static void UpdateLine(JournalVoucherLine line, JournalVoucherLineRequest request)
    {
        line.ChartOfAccountId = request.ChartOfAccountId;
        line.Side = request.Side;
        line.Amount = decimal.Parse(
            request.Amount.Trim(),
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture);
        line.Description = NormalizeOptional(request.Description);
    }

    private async Task LoadLinesWithAccountsAsync(
        JournalVoucher voucher,
        CancellationToken cancellationToken)
    {
        await db.Entry(voucher).Collection(x => x.Lines).Query()
            .Include(x => x.ChartOfAccount)
            .LoadAsync(cancellationToken);
    }

    private static bool TryParseAmount(string? value, out decimal amount)
    {
        amount = 0;
        if (string.IsNullOrWhiteSpace(value) ||
            !decimal.TryParse(
                value.Trim(),
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out amount))
        {
            return false;
        }

        return amount > 0 &&
            amount <= MaximumLineAmount &&
            decimal.Round(amount, 4) == amount;
    }

    private static string? NormalizeOptional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static JournalVoucherResponse ToResponse(JournalVoucher voucher) =>
        new(
            voucher.Id,
            voucher.TransactionDate,
            voucher.Description,
            voucher.Reference,
            voucher.CurrencyCode,
            voucher.Status,
            voucher.Posting?.PostingDate,
            voucher.Posting?.PostedAt,
            voucher.Posting?.PostedById,
            voucher.ReversalOfPosting?.JournalVoucherId,
            voucher.ReversalReason,
            voucher.Posting?.ReversalVouchers.FirstOrDefault()?.Id,
            voucher.Posting?.ReversalVouchers.FirstOrDefault()?.Status,
            FormatAmount(voucher.Lines.Where(x => x.Side == JournalEntrySide.Debit).Sum(x => x.Amount)),
            FormatAmount(voucher.Lines.Where(x => x.Side == JournalEntrySide.Credit).Sum(x => x.Amount)),
            voucher.Lines.Select(line => new JournalVoucherLineResponse(
                line.Id,
                line.ChartOfAccountId,
                line.ChartOfAccount?.Code ?? string.Empty,
                line.ChartOfAccount?.Name ?? string.Empty,
                line.Side,
                FormatAmount(line.Amount),
                line.Description)).ToList(),
            voucher.BranchId);

    private static bool IsExactReversal(JournalVoucher voucher, JournalPosting originalPosting)
    {
        var originalEntries = originalPosting.Entries
                .Select(entry => (
                    entry.ChartOfAccountId,
                    Side: entry.Side == JournalEntrySide.Debit
                        ? JournalEntrySide.Credit
                        : JournalEntrySide.Debit,
                    entry.Amount,
                    entry.Description))
                .OrderBy(entry => entry.ChartOfAccountId)
                .ThenBy(entry => entry.Side)
                .ThenBy(entry => entry.Amount)
                .ThenBy(entry => entry.Description, StringComparer.Ordinal)
                .ToArray();
        var reversalLines = voucher.Lines
                .Select(line => (
                    line.ChartOfAccountId,
                    line.Side,
                    line.Amount,
                    line.Description))
                .OrderBy(line => line.ChartOfAccountId)
                .ThenBy(line => line.Side)
                .ThenBy(line => line.Amount)
                .ThenBy(line => line.Description, StringComparer.Ordinal)
                .ToArray();
        return originalEntries.SequenceEqual(reversalLines);
    }

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.####", CultureInfo.InvariantCulture);
}
