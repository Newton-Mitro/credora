using Credora.Api.Authorization;
using Credora.Domain.Accounting;
using Credora.Domain.Loans;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Credora.Api.Loans;

public sealed class LoanDueDateAutomationService(
    CredoraDbContext db,
    RequestOrganizationContext organization,
    TimeProvider timeProvider)
{
    private const int MaximumAttempts = 5;

    public async Task<int> ProcessAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var now = timeProvider.GetUtcNow();
        var staleBefore = now - TimeSpan.FromMinutes(30);
        await db.LoanDueDateAutomationJobs.IgnoreQueryFilters()
            .Where(x =>
                x.Status == LoanDueDateAutomationStatus.Processing &&
                x.ProcessingStartedAt <= staleBefore)
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.Status, LoanDueDateAutomationStatus.Pending)
                .SetProperty(x => x.ProcessingStartedAt, (DateTimeOffset?)null)
                .SetProperty(x => x.NextAttemptAt, now.AddMinutes(15))
                .SetProperty(x => x.LastError, "Processing abandoned; retry scheduled.")
                .SetProperty(x => x.UpdatedAt, now),
                cancellationToken);
        var organizationIds = await db.Organizations
            .IgnoreQueryFilters()
            .Where(x => x.Status == OrganizationStatus.Active)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var processed = 0;
        foreach (var organizationId in organizationIds)
        {
            organization.SetOrganization(organizationId);
            var actorId = await FindActorAsync(organizationId, cancellationToken);
            if (!actorId.HasValue) continue;
            organization.SetActor(actorId.Value);

            var accounts = await db.LoanAccounts.IgnoreQueryFilters()
                .Where(x =>
                    x.OrganizationId == organizationId &&
                    x.Status == LoanAccountStatus.Active)
                .Include(x => x.SubledgerEntries)
                .Include(x => x.LoanApplication)
                    .ThenInclude(application => application.RepaymentSchedule)
                        .ThenInclude(schedule => schedule!.Installments)
                            .ThenInclude(installment => installment.RepaymentEntries)
                .ToListAsync(cancellationToken);

            foreach (var account in accounts)
            {
                var schedule = account.LoanApplication?.RepaymentSchedule;
                if (schedule is null) continue;

                foreach (var installment in schedule.Installments
                             .Where(x => x.DueDate <= today)
                             .OrderBy(x => x.DueDate)
                             .ThenBy(x => x.InstallmentNumber))
                {
                    if (installment.InterestAmount > 0 &&
                        account.LoanReceivableAccountId.HasValue &&
                        account.InterestIncomeAccountId.HasValue &&
                        !account.SubledgerEntries.Any(x =>
                            x.RepaymentInstallmentId == installment.Id &&
                            x.Type == LoanAccountSubledgerEntryType.InterestAccrual))
                    {
                        processed += await AccrueInterestAsync(
                            organizationId,
                            account,
                            installment,
                            actorId.Value,
                            today,
                            cancellationToken);
                    }

                    var overdueDate = installment.DueDate.AddDays(schedule.GracePeriodDays);
                    if (today > overdueDate &&
                        installment.LateFeeAmount == 0 &&
                        schedule.LateFeePercent.HasValue &&
                        schedule.LateFeePercent.Value > 0 &&
                        account.LoanReceivableAccountId.HasValue &&
                        account.LateFeeIncomeAccountId.HasValue &&
                        !account.SubledgerEntries.Any(x =>
                            x.RepaymentInstallmentId == installment.Id &&
                            x.Type == LoanAccountSubledgerEntryType.ChargeAssessment))
                    {
                        processed += await AssessLateFeeAsync(
                            organizationId,
                            account,
                            installment,
                            schedule.LateFeePercent.Value,
                            actorId.Value,
                            today,
                            cancellationToken);
                    }
                }
                await RefreshArrearsSnapshotsAsync(
                    organizationId,
                    accounts,
                    today,
                    cancellationToken);
            }
        }
        return processed;
    }

    private async Task RefreshArrearsSnapshotsAsync(
        Guid organizationId,
        IReadOnlyList<LoanAccount> accounts,
        DateOnly snapshotDate,
        CancellationToken cancellationToken)
    {
        foreach (var account in accounts)
        {
            var schedule = account.LoanApplication?.RepaymentSchedule;
            decimal principalOverdue = 0m;
            decimal interestOverdue = 0m;
            decimal chargesOverdue = 0m;
            var maximumDaysPastDue = 0;

            if (schedule is not null)
            {
                foreach (var installment in schedule.Installments)
                {
                    var overdueDate = installment.DueDate.AddDays(schedule.GracePeriodDays);
                    if (overdueDate >= snapshotDate) continue;
                    var confirmedAmount = installment.RepaymentEntries
                        .Where(x =>
                            x.ReceiptConfirmation is not null &&
                            x.PaymentDate <= snapshotDate &&
                            !x.IsReversed)
                        .Sum(x => x.Amount);
                    var remainingScheduled = decimal.Max(
                        0m,
                        installment.ScheduledAmount - confirmedAmount);
                    if (remainingScheduled <= 0) continue;

                    var interestRemaining = decimal.Max(
                        0m,
                        installment.InterestAmount -
                        decimal.Min(confirmedAmount, installment.InterestAmount));
                    var principalRemaining = decimal.Max(
                        0m,
                        installment.PrincipalAmount -
                        decimal.Max(0m, confirmedAmount - installment.InterestAmount));
                    principalOverdue += principalRemaining;
                    interestOverdue += interestRemaining;
                    chargesOverdue += installment.LateFeeAmount;
                    maximumDaysPastDue = Math.Max(
                        maximumDaysPastDue,
                        snapshotDate.DayNumber - overdueDate.DayNumber);
                }
            }

            var bucket = maximumDaysPastDue switch
            {
                0 => "Current",
                <= 30 => "1-30",
                <= 60 => "31-60",
                <= 90 => "61-90",
                _ => "Over-90"
            };
            var snapshot = await db.LoanArrearsSnapshots.IgnoreQueryFilters()
                .SingleOrDefaultAsync(x =>
                    x.OrganizationId == organizationId &&
                    x.LoanAccountId == account.Id &&
                    x.SnapshotDate == snapshotDate,
                    cancellationToken);
            if (snapshot is null)
            {
                snapshot = new LoanArrearsSnapshot
                {
                    OrganizationId = organizationId,
                    LoanAccountId = account.Id,
                    LoanApplicationId = account.LoanApplicationId,
                    SnapshotDate = snapshotDate,
                    PrincipalOverdue = principalOverdue,
                    InterestOverdue = interestOverdue,
                    ChargesOverdue = chargesOverdue,
                    DaysPastDue = maximumDaysPastDue,
                    ArrearsBucket = bucket
                };
                db.LoanArrearsSnapshots.Add(snapshot);
            }
            else
            {
                snapshot.PrincipalOverdue = principalOverdue;
                snapshot.InterestOverdue = interestOverdue;
                snapshot.ChargesOverdue = chargesOverdue;
                snapshot.DaysPastDue = maximumDaysPastDue;
                snapshot.ArrearsBucket = bucket;
            }
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Guid?> FindActorAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var assignment = await db.OrganizationUserAssignments.IgnoreQueryFilters()
            .AsNoTracking()
            .Include(x => x.Role)
                .ThenInclude(role => role.Permissions)
            .Include(x => x.RoleAssignments)
                .ThenInclude(roleAssignment => roleAssignment.Role)
                .ThenInclude(role => role.Permissions)
            .Include(x => x.User)
            .Where(x =>
                x.OrganizationId == organizationId &&
                x.IsActive &&
                x.Role.OrganizationId == organizationId &&
                (x.Role.Permissions.Any(permission =>
                    permission.PermissionCode == PermissionCodes.LoanApplicationAccrueInterest ||
                    permission.PermissionCode == PermissionCodes.LoanApplicationAssessLateFee) ||
                 x.RoleAssignments.Any(roleAssignment => roleAssignment.Role.Permissions.Any(permission =>
                     permission.PermissionCode == PermissionCodes.LoanApplicationAccrueInterest ||
                     permission.PermissionCode == PermissionCodes.LoanApplicationAssessLateFee))))
            .Where(x =>
                x.User.IsActive &&
                x.User.EmailConfirmed &&
                (x.User.LockoutEnd == null || x.User.LockoutEnd <= timeProvider.GetUtcNow()))
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.UserId)
            .FirstOrDefaultAsync(cancellationToken);
        return assignment?.UserId;
    }

    private async Task<int> AccrueInterestAsync(
        Guid organizationId,
        LoanAccount account,
        LoanApplicationRepaymentInstallment installment,
        Guid actorId,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var job = await EnsureJobAsync(
            organizationId,
            account,
            installment,
            LoanDueDateAutomationAction.InterestAccrual,
            cancellationToken);
        if (job.Status is LoanDueDateAutomationStatus.Succeeded or
            LoanDueDateAutomationStatus.Cancelled ||
            job.AttemptCount >= MaximumAttempts ||
            job.NextAttemptAt > now)
        {
            return 0;
        }
        job.Status = LoanDueDateAutomationStatus.Processing;
        job.AttemptCount++;
        job.ProcessingStartedAt = now;
        job.LastError = null;
        job.NextAttemptAt = null;
        await db.SaveChangesAsync(cancellationToken);

        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken)
            : null;
        try
        {
            var hasOpenPeriod = await db.AccountingPeriods.IgnoreQueryFilters().AnyAsync(
                period =>
                    period.OrganizationId == organizationId &&
                    !period.IsClosed &&
                    period.StartDate <= installment.DueDate &&
                    period.EndDate >= installment.DueDate,
                cancellationToken);
            if (!hasOpenPeriod)
            {
                await DeferJobAsync(job, "The installment date is outside an open accounting period.", cancellationToken);
                return 0;
            }

            var receivable = await db.ChartOfAccounts.IgnoreQueryFilters().SingleOrDefaultAsync(
                x =>
                    x.OrganizationId == organizationId &&
                    x.Id == account.LoanReceivableAccountId &&
                    x.AccountType == ChartAccountType.Asset &&
                    x.IsActive &&
                    x.AllowDirectPosting,
                cancellationToken);
            var income = await db.ChartOfAccounts.IgnoreQueryFilters().SingleOrDefaultAsync(
                x =>
                    x.OrganizationId == organizationId &&
                    x.Id == account.InterestIncomeAccountId &&
                    x.AccountType == ChartAccountType.Income &&
                    x.IsActive &&
                    x.AllowDirectPosting,
                cancellationToken);
            if (receivable is null || income is null)
            {
                await DeferJobAsync(job, "The loan receivable or interest-income account is not ready.", cancellationToken);
                return 0;
            }

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var description = $"Automatic loan interest accrual {account.AccountReference} installment {installment.InstallmentNumber}";
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = receivable.Id,
                    Side = JournalEntrySide.Debit,
                    Amount = installment.InterestAmount,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = income.Id,
                    Side = JournalEntrySide.Credit,
                    Amount = installment.InterestAmount,
                    Description = description
                }
            };
            var voucher = CreateVoucher(
                organizationId,
                account,
                installment.DueDate,
                description,
                $"LAI-{account.Id:N}",
                voucherId,
                lines,
                actorId);
            var posting = CreatePosting(
                organizationId,
                account,
                voucherId,
                postingId,
                installment.DueDate,
                actorId,
                installment.Id,
                lines,
                timeProvider.GetUtcNow());
            voucher.Posting = posting;

            var entry = account.AccrueScheduledInterest(
                installment,
                installment.Id,
                postingId,
                actorId,
                timeProvider.GetUtcNow());
            db.JournalVouchers.Add(voucher);
            db.LoanAccountSubledgerEntries.Add(entry);
            await db.SaveChangesAsync(cancellationToken);
            job.Status = LoanDueDateAutomationStatus.Succeeded;
            job.CompletedAt = timeProvider.GetUtcNow();
            job.JournalPostingId = postingId;
            job.ProcessingStartedAt = null;
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return 1;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            await DeferJobAsync(job, "A duplicate accounting posting was detected.", cancellationToken);
            return 0;
        }
        catch (Exception exception)
        {
            await DeferJobAsync(job, exception.GetType().Name, cancellationToken);
            return 0;
        }
    }

    private async Task<int> AssessLateFeeAsync(
        Guid organizationId,
        LoanAccount account,
        LoanApplicationRepaymentInstallment installment,
        decimal lateFeePercent,
        Guid actorId,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var job = await EnsureJobAsync(
            organizationId,
            account,
            installment,
            LoanDueDateAutomationAction.LateFeeAssessment,
            cancellationToken);
        if (job.Status is LoanDueDateAutomationStatus.Succeeded or
            LoanDueDateAutomationStatus.Cancelled ||
            job.AttemptCount >= MaximumAttempts ||
            job.NextAttemptAt > now)
        {
            return 0;
        }
        job.Status = LoanDueDateAutomationStatus.Processing;
        job.AttemptCount++;
        job.ProcessingStartedAt = now;
        job.LastError = null;
        job.NextAttemptAt = null;
        await db.SaveChangesAsync(cancellationToken);

        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken)
            : null;
        try
        {
            var hasOpenPeriod = await db.AccountingPeriods.IgnoreQueryFilters().AnyAsync(
                period =>
                    period.OrganizationId == organizationId &&
                    !period.IsClosed &&
                    period.StartDate <= today &&
                    period.EndDate >= today,
                cancellationToken);
            if (!hasOpenPeriod)
            {
                await DeferJobAsync(job, "The late-fee date is outside an open accounting period.", cancellationToken);
                return 0;
            }

            var receivable = await db.ChartOfAccounts.IgnoreQueryFilters().SingleOrDefaultAsync(
                x =>
                    x.OrganizationId == organizationId &&
                    x.Id == account.LoanReceivableAccountId &&
                    x.AccountType == ChartAccountType.Asset &&
                    x.IsActive &&
                    x.AllowDirectPosting,
                cancellationToken);
            var income = await db.ChartOfAccounts.IgnoreQueryFilters().SingleOrDefaultAsync(
                x =>
                    x.OrganizationId == organizationId &&
                    x.Id == account.LateFeeIncomeAccountId &&
                    x.AccountType == ChartAccountType.Income &&
                    x.IsActive &&
                    x.AllowDirectPosting,
                cancellationToken);
            if (receivable is null || income is null)
            {
                await DeferJobAsync(job, "The loan receivable or late-fee-income account is not ready.", cancellationToken);
                return 0;
            }

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var lateFeeIdempotencyKey = Guid.NewGuid();
            var description = $"Automatic loan late fee {account.AccountReference} installment {installment.InstallmentNumber}";
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = receivable.Id,
                    Side = JournalEntrySide.Debit,
                    Amount = 0m,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = income.Id,
                    Side = JournalEntrySide.Credit,
                    Amount = 0m,
                    Description = description
                }
            };
            var entry = account.AssessLateFee(
                installment,
                lateFeePercent,
                lateFeeIdempotencyKey,
                postingId,
                actorId,
                timeProvider.GetUtcNow());
            lines[0].Amount = entry.Amount;
            lines[1].Amount = entry.Amount;

            var voucher = CreateVoucher(
                organizationId,
                account,
                today,
                description,
                $"LAF-{account.Id:N}",
                voucherId,
                lines,
                actorId);
            var posting = CreatePosting(
                organizationId,
                account,
                voucherId,
                postingId,
                today,
                actorId,
                lateFeeIdempotencyKey,
                lines,
                timeProvider.GetUtcNow());
            voucher.Posting = posting;
            db.JournalVouchers.Add(voucher);
            db.LoanAccountSubledgerEntries.Add(entry);
            await db.SaveChangesAsync(cancellationToken);
            job.Status = LoanDueDateAutomationStatus.Succeeded;
            job.CompletedAt = timeProvider.GetUtcNow();
            job.JournalPostingId = postingId;
            job.ProcessingStartedAt = null;
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return 1;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            await DeferJobAsync(job, "A duplicate accounting posting was detected.", cancellationToken);
            return 0;
        }
        catch (Exception exception)
        {
            await DeferJobAsync(job, exception.GetType().Name, cancellationToken);
            return 0;
        }
    }

    private async Task<LoanDueDateAutomationJob> EnsureJobAsync(
        Guid organizationId,
        LoanAccount account,
        LoanApplicationRepaymentInstallment installment,
        LoanDueDateAutomationAction action,
        CancellationToken cancellationToken)
    {
        var job = await db.LoanDueDateAutomationJobs.IgnoreQueryFilters()
            .SingleOrDefaultAsync(x =>
                x.OrganizationId == organizationId &&
                x.LoanAccountId == account.Id &&
                x.RepaymentInstallmentId == installment.Id &&
                x.Action == action,
                cancellationToken);
        if (job is not null) return job;

        job = new LoanDueDateAutomationJob
        {
            OrganizationId = organizationId,
            LoanAccountId = account.Id,
            RepaymentInstallmentId = installment.Id,
            Action = action,
            Status = LoanDueDateAutomationStatus.Pending,
            AttemptCount = 0,
            IdempotencyKey = Guid.NewGuid()
        };
        db.LoanDueDateAutomationJobs.Add(job);
        await db.SaveChangesAsync(cancellationToken);
        return job;
    }

    private async Task DeferJobAsync(
        LoanDueDateAutomationJob job,
        string error,
        CancellationToken cancellationToken)
    {
        job.ProcessingStartedAt = null;
        job.LastError = error.Length <= 1000 ? error : error[..1000];
        if (job.AttemptCount >= MaximumAttempts)
        {
            job.Status = LoanDueDateAutomationStatus.Failed;
            job.NextAttemptAt = null;
            job.CompletedAt = timeProvider.GetUtcNow();
        }
        else
        {
            var delayMinutes = Math.Min(240, 15 * (int)Math.Pow(2, job.AttemptCount - 1));
            job.Status = LoanDueDateAutomationStatus.Pending;
            job.NextAttemptAt = timeProvider.GetUtcNow().AddMinutes(delayMinutes);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private static JournalVoucher CreateVoucher(
        Guid organizationId,
        LoanAccount account,
        DateOnly transactionDate,
        string description,
        string reference,
        Guid voucherId,
        JournalVoucherLine[] lines,
        Guid actorId) =>
        new()
        {
            Id = voucherId,
            OrganizationId = organizationId,
            BranchId = account.BranchId,
            TransactionDate = transactionDate,
            Description = description,
            Reference = reference,
            CurrencyCode = account.CurrencyCode,
            Status = JournalVoucherStatus.Posted,
            CreatedById = actorId,
            Lines = lines
        };

    private static JournalPosting CreatePosting(
        Guid organizationId,
        LoanAccount account,
        Guid voucherId,
        Guid postingId,
        DateOnly postingDate,
        Guid actorId,
        Guid idempotencyKey,
        JournalVoucherLine[] lines,
        DateTimeOffset postedAt) =>
        new()
        {
            Id = postingId,
            OrganizationId = organizationId,
            BranchId = account.BranchId,
            JournalVoucherId = voucherId,
            PostingDate = postingDate,
            PostedAt = postedAt,
            PostedById = actorId,
            IdempotencyKey = idempotencyKey,
            Entries = lines.Select(line => new JournalLedgerEntry
            {
                OrganizationId = organizationId,
                BranchId = account.BranchId,
                JournalPostingId = postingId,
                JournalVoucherLineId = line.Id,
                ChartOfAccountId = line.ChartOfAccountId,
                Side = line.Side,
                Amount = line.Amount,
                Description = line.Description
            }).ToList()
        };
}
