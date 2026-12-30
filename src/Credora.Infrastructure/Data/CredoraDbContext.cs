using Credora.Domain.Common;
using Credora.Domain.Accounting;
using Credora.Domain.Audit;
using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Memberships;
using Credora.Domain.Loans;
using Credora.Domain.Organizations;
using Credora.Domain.Payments;
using Credora.Domain.Inventory;
using Credora.Domain.HR;
using Credora.Domain.Notifications;
using Credora.Domain.Shares;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Audit;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Credora.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data;

public sealed class CredoraDbContext(
    DbContextOptions<CredoraDbContext> options,
    IOrganizationContext organizationContext,
    ICurrentActorContext actorContext,
    IDataProtectionProvider dataProtectionProvider,
    AuditChangeRecorder? auditChangeRecorder = null)
    : IdentityDbContext<CredoraUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<OrganizationEntity> Organizations => Set<OrganizationEntity>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<BranchBusinessDay> BranchBusinessDays => Set<BranchBusinessDay>();
    public DbSet<TellerSession> TellerSessions => Set<TellerSession>();
    public DbSet<TellerCashTransfer> TellerCashTransfers => Set<TellerCashTransfer>();
    public DbSet<ChartOfAccount> ChartOfAccounts => Set<ChartOfAccount>();
    public DbSet<AccountingPeriod> AccountingPeriods => Set<AccountingPeriod>();
    public DbSet<JournalVoucher> JournalVouchers => Set<JournalVoucher>();
    public DbSet<JournalVoucherLine> JournalVoucherLines => Set<JournalVoucherLine>();
    public DbSet<JournalPosting> JournalPostings => Set<JournalPosting>();
    public DbSet<JournalLedgerEntry> JournalLedgerEntries => Set<JournalLedgerEntry>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerActivity> CustomerActivities => Set<CustomerActivity>();
    public DbSet<ShareProduct> ShareProducts => Set<ShareProduct>();
    public DbSet<ShareProductPolicyVersion> ShareProductPolicyVersions => Set<ShareProductPolicyVersion>();
    public DbSet<ShareAccount> ShareAccounts => Set<ShareAccount>();
    public DbSet<SharePurchaseTransaction> SharePurchaseTransactions => Set<SharePurchaseTransaction>();
    public DbSet<DepositProduct> DepositProducts => Set<DepositProduct>();
    public DbSet<DepositProductPolicyVersion> DepositProductPolicyVersions => Set<DepositProductPolicyVersion>();
    public DbSet<DepositAccount> DepositAccounts => Set<DepositAccount>();
    public DbSet<DepositCashTransaction> DepositCashTransactions => Set<DepositCashTransaction>();
    public DbSet<DepositAccountOpeningDecisionRecord> DepositAccountOpeningDecisionRecords => Set<DepositAccountOpeningDecisionRecord>();
    public DbSet<LoanProduct> LoanProducts => Set<LoanProduct>();
    public DbSet<LoanProductPolicyVersion> LoanProductPolicyVersions => Set<LoanProductPolicyVersion>();
    public DbSet<LoanApplication> LoanApplications => Set<LoanApplication>();
    public DbSet<LoanEligibilityAssessment> LoanEligibilityAssessments => Set<LoanEligibilityAssessment>();
    public DbSet<LoanApplicationApproval> LoanApplicationApprovals => Set<LoanApplicationApproval>();
    public DbSet<LoanApplicationGuarantor> LoanApplicationGuarantors => Set<LoanApplicationGuarantor>();
    public DbSet<LoanApplicationCollateral> LoanApplicationCollateral => Set<LoanApplicationCollateral>();
    public DbSet<LoanApplicationSanction> LoanApplicationSanctions => Set<LoanApplicationSanction>();
    public DbSet<LoanApplicationDisbursementRequest> LoanApplicationDisbursementRequests => Set<LoanApplicationDisbursementRequest>();
    public DbSet<LoanApplicationDisbursementRecord> LoanApplicationDisbursementRecords => Set<LoanApplicationDisbursementRecord>();
    public DbSet<LoanAccount> LoanAccounts => Set<LoanAccount>();
    public DbSet<LoanAccountSubledgerEntry> LoanAccountSubledgerEntries => Set<LoanAccountSubledgerEntry>();
    public DbSet<LoanAccountLifecycleAction> LoanAccountLifecycleActions => Set<LoanAccountLifecycleAction>();
    public DbSet<LoanDueDateAutomationJob> LoanDueDateAutomationJobs => Set<LoanDueDateAutomationJob>();
    public DbSet<LoanChargeReversal> LoanChargeReversals => Set<LoanChargeReversal>();
    public DbSet<LoanArrearsSnapshot> LoanArrearsSnapshots => Set<LoanArrearsSnapshot>();
    public DbSet<LoanApplicationRepaymentSchedule> LoanApplicationRepaymentSchedules => Set<LoanApplicationRepaymentSchedule>();
    public DbSet<LoanApplicationRepaymentInstallment> LoanApplicationRepaymentInstallments => Set<LoanApplicationRepaymentInstallment>();
    public DbSet<LoanApplicationRepaymentEntry> LoanApplicationRepaymentEntries => Set<LoanApplicationRepaymentEntry>();
    public DbSet<LoanApplicationRepaymentReceiptConfirmation> LoanApplicationRepaymentReceiptConfirmations => Set<LoanApplicationRepaymentReceiptConfirmation>();
    public DbSet<LoanApplicationRepaymentReversal> LoanApplicationRepaymentReversals => Set<LoanApplicationRepaymentReversal>();
    public DbSet<LoanApplicationRestructuringRequest> LoanApplicationRestructuringRequests => Set<LoanApplicationRestructuringRequest>();
    public DbSet<LoanApplicationRestructuringAssessment> LoanApplicationRestructuringAssessments => Set<LoanApplicationRestructuringAssessment>();
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();
    public DbSet<CustomerKycReview> CustomerKycReviews => Set<CustomerKycReview>();
    public DbSet<CustomerDocument> CustomerDocuments => Set<CustomerDocument>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<CustomerRelatedParty> CustomerRelatedParties => Set<CustomerRelatedParty>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<MembershipApplication> MembershipApplications => Set<MembershipApplication>();
    public DbSet<ShareSubscription> ShareSubscriptions => Set<ShareSubscription>();
    public DbSet<ShareSubscriptionDecisionRecord> ShareSubscriptionDecisionRecords => Set<ShareSubscriptionDecisionRecord>();
    public DbSet<OrganizationRole> OrganizationRoles => Set<OrganizationRole>();
    public DbSet<OrganizationRolePermission> OrganizationRolePermissions => Set<OrganizationRolePermission>();
    public DbSet<OrganizationUserAssignment> OrganizationUserAssignments => Set<OrganizationUserAssignment>();
    public DbSet<OrganizationUserAssignmentRole> OrganizationUserAssignmentRoles => Set<OrganizationUserAssignmentRole>();
    public DbSet<OrganizationInvitation> OrganizationInvitations => Set<OrganizationInvitation>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<MfaEmailOtpChallenge> MfaEmailOtpChallenges => Set<MfaEmailOtpChallenge>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<StockLocation> StockLocations => Set<StockLocation>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryPurchaseOrder> InventoryPurchaseOrders => Set<InventoryPurchaseOrder>();
    public DbSet<InventoryPurchaseOrderLine> InventoryPurchaseOrderLines => Set<InventoryPurchaseOrderLine>();
    public DbSet<InventoryStockMovement> InventoryStockMovements => Set<InventoryStockMovement>();
    public DbSet<InventoryValuationLot> InventoryValuationLots => Set<InventoryValuationLot>();
    public DbSet<FixedAsset> FixedAssets => Set<FixedAsset>();
    public DbSet<FixedAssetDepreciationRun> FixedAssetDepreciationRuns => Set<FixedAssetDepreciationRun>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<SalaryStructure> SalaryStructures => Set<SalaryStructure>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<PayrollRunSalaryLine> PayrollRunSalaryLines => Set<PayrollRunSalaryLine>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<OrganizationLeaveCalendar> OrganizationLeaveCalendars => Set<OrganizationLeaveCalendar>();
    public DbSet<LeaveCalendarHoliday> LeaveCalendarHolidays => Set<LeaveCalendarHoliday>();
    public DbSet<EmployeeLeaveRequest> EmployeeLeaveRequests => Set<EmployeeLeaveRequest>();
    public DbSet<EmployeeLeaveRequestYearAllocation> EmployeeLeaveRequestYearAllocations =>
        Set<EmployeeLeaveRequestYearAllocation>();
    public DbSet<MemberPortalAccount> MemberPortalAccounts => Set<MemberPortalAccount>();
    public DbSet<NotificationMessage> NotificationMessages => Set<NotificationMessage>();
    public DbSet<NotificationDeliveryAttempt> NotificationDeliveryAttempts => Set<NotificationDeliveryAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        var authenticatorKeyProtector = dataProtectionProvider.CreateProtector("Credora.Identity.AuthenticatorKey.v1");
        modelBuilder.Entity<IdentityUserToken<Guid>>()
            .Property(x => x.Value)
            .HasConversion(new ValueConverter<string?, string?>(
                value => value == null ? null : authenticatorKeyProtector.Protect(value),
                value => value == null ? null : authenticatorKeyProtector.Unprotect(value)));
        modelBuilder.Entity<CredoraUser>()
            .Property(x => x.ProfilePhotoContentType)
            .HasMaxLength(100);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CredoraDbContext).Assembly);
        modelBuilder.Entity<Branch>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<BranchBusinessDay>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<TellerSession>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<TellerCashTransfer>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<ChartOfAccount>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<AccountingPeriod>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<JournalVoucher>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<JournalVoucherLine>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<JournalPosting>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<JournalLedgerEntry>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<Customer>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<CustomerActivity>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<ShareProduct>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<ShareProductPolicyVersion>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<ShareAccount>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<SharePurchaseTransaction>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<DepositProduct>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<DepositProductPolicyVersion>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<DepositAccount>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<DepositCashTransaction>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<DepositAccountOpeningDecisionRecord>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanProduct>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanProductPolicyVersion>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplication>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanEligibilityAssessment>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationApproval>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationGuarantor>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationCollateral>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationSanction>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationDisbursementRequest>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationDisbursementRecord>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanAccount>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanAccountSubledgerEntry>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanAccountLifecycleAction>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanDueDateAutomationJob>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanChargeReversal>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanArrearsSnapshot>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationRepaymentSchedule>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationRepaymentInstallment>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationRepaymentEntry>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationRepaymentReceiptConfirmation>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationRepaymentReversal>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationRestructuringRequest>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LoanApplicationRestructuringAssessment>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<CustomerAddress>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<CustomerKycReview>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<CustomerDocument>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<CustomerRelatedParty>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<AuditEvent>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<Member>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<MembershipApplication>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<ShareSubscription>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<ShareSubscriptionDecisionRecord>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<OrganizationRole>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<OrganizationRolePermission>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<OrganizationUserAssignment>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<OrganizationUserAssignmentRole>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<OrganizationInvitation>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<PaymentTransaction>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<Supplier>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<InventoryPurchaseOrder>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<InventoryPurchaseOrderLine>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<StockLocation>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<InventoryItem>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<InventoryStockMovement>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<InventoryValuationLot>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<FixedAsset>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<FixedAssetDepreciationRun>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<Employee>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LeaveType>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<OrganizationLeaveCalendar>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LeaveCalendarHoliday>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<EmployeeLeaveRequest>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<EmployeeLeaveRequestYearAllocation>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<LeaveType>()
            .HasIndex(x => new { x.OrganizationId, x.Code })
            .IsUnique();
        modelBuilder.Entity<OrganizationLeaveCalendar>()
            .HasIndex(x => x.OrganizationId)
            .IsUnique();
        modelBuilder.Entity<LeaveCalendarHoliday>()
            .HasIndex(x => new { x.OrganizationId, x.Date })
            .IsUnique();
        modelBuilder.Entity<EmployeeLeaveRequestYearAllocation>()
            .HasIndex(x => new { x.LeaveRequestId, x.LeaveYear })
            .IsUnique();
        modelBuilder.Entity<LeaveType>()
            .Property(x => x.AnnualEntitlementDays)
            .HasPrecision(6, 2);
        modelBuilder.Entity<LeaveType>()
            .Property(x => x.CarryoverCapDays)
            .HasPrecision(6, 2);
        modelBuilder.Entity<EmployeeLeaveRequest>()
            .Property(x => x.DaysRequested)
            .HasPrecision(6, 2);
        modelBuilder.Entity<EmployeeLeaveRequestYearAllocation>()
            .Property(x => x.DaysRequested)
            .HasPrecision(6, 2);
        modelBuilder.Entity<LeaveType>().Property(x => x.Code).HasMaxLength(30);
        modelBuilder.Entity<LeaveType>().Property(x => x.Name).HasMaxLength(100);
        modelBuilder.Entity<EmployeeLeaveRequest>().Property(x => x.Reason).HasMaxLength(1000);
        modelBuilder.Entity<EmployeeLeaveRequest>().Property(x => x.ResolutionNotes).HasMaxLength(500);
        modelBuilder.Entity<LeaveCalendarHoliday>().Property(x => x.Name).HasMaxLength(100);
        modelBuilder.Entity<EmployeeLeaveRequest>()
            .HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<EmployeeLeaveRequest>()
            .HasOne(x => x.LeaveType)
            .WithMany()
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<EmployeeLeaveRequestYearAllocation>()
            .HasOne<EmployeeLeaveRequest>()
            .WithMany()
            .HasForeignKey(x => x.LeaveRequestId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AttendanceRecord>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<SalaryStructure>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<PayrollRun>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<PayrollRunSalaryLine>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<NotificationMessage>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<NotificationDeliveryAttempt>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
        modelBuilder.Entity<MemberPortalAccount>().HasQueryFilter(x =>
            x.OrganizationId == organizationContext.OrganizationId);
    }

    public override int SaveChanges() => SaveChanges(acceptAllChangesOnSuccess: true);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepareChanges();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken);

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        PrepareChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void PrepareChanges()
    {
        auditChangeRecorder?.Capture(ChangeTracker.Entries());

        if (ChangeTracker.Entries<JournalPosting>().Any(entry =>
                entry.State is EntityState.Modified or EntityState.Deleted) ||
            ChangeTracker.Entries<JournalLedgerEntry>().Any(entry =>
                entry.State is EntityState.Modified or EntityState.Deleted))
        {
            throw new InvalidOperationException("Posted journal records are immutable.");
        }

        if (ChangeTracker.Entries<JournalVoucher>().Any(entry =>
                (entry.State is EntityState.Modified or EntityState.Deleted) &&
                entry.Property(x => x.Status).OriginalValue != JournalVoucherStatus.Draft))
        {
            throw new InvalidOperationException("Posted journal vouchers are immutable.");
        }

        if (ChangeTracker.Entries<BranchBusinessDay>().Any(entry =>
                (entry.State is EntityState.Modified or EntityState.Deleted) &&
                entry.Property(x => x.IsClosed).OriginalValue))
        {
            throw new InvalidOperationException("Closed branch business days are immutable.");
        }

        if (ChangeTracker.Entries<TellerSession>().Any(entry =>
                (entry.State is EntityState.Modified or EntityState.Deleted) &&
                entry.Property(x => x.IsClosed).OriginalValue))
        {
            throw new InvalidOperationException("Closed teller sessions are immutable.");
        }

        if (ChangeTracker.Entries<TellerCashTransfer>().Any(entry =>
                (entry.State is EntityState.Modified or EntityState.Deleted) &&
                entry.Property(x => x.Status).OriginalValue != TellerCashTransferStatus.Pending))
        {
            throw new InvalidOperationException("Resolved teller cash transfers are immutable.");
        }

        if (ChangeTracker.Entries<DepositCashTransaction>().Any(entry =>
                (entry.State is EntityState.Modified or EntityState.Deleted) &&
                entry.Property(x => x.Status).OriginalValue != DepositCashTransactionStatus.PendingApproval))
        {
            throw new InvalidOperationException("Resolved deposit cash transactions are immutable.");
        }

        var utcNow = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = utcNow;
                entry.Entity.CreatedById ??= actorContext.UserId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = utcNow;
                entry.Entity.UpdatedById ??= actorContext.UserId;
            }
        }

        foreach (var entry in ChangeTracker.Entries<OrganizationScopedEntity>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                EnsureActiveOrganization(entry.Entity.OrganizationId);
            }
        }

        foreach (var entry in ChangeTracker.Entries<OrganizationUserAssignment>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                EnsureActiveOrganization(entry.Entity.OrganizationId);
            }
        }

        foreach (var entry in ChangeTracker.Entries<OrganizationRolePermission>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                EnsureActiveOrganization(entry.Entity.OrganizationId);
            }
        }
    }

    private void EnsureActiveOrganization(Guid entityOrganizationId)
    {
        if (!organizationContext.OrganizationId.HasValue)
        {
            throw new InvalidOperationException("An organization context is required for organization-owned records.");
        }

        if (entityOrganizationId != organizationContext.OrganizationId.Value)
        {
            throw new InvalidOperationException("The organization-owned record does not match the active organization.");
        }
    }
}
