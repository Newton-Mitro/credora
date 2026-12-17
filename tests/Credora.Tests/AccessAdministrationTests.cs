using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Api.Authorization;
using Credora.Api.Accounting;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Credora.Domain.Organizations;
using Credora.Domain.Accounting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class AccessAdministrationTests
{
    [Fact]
    public async Task UpdateRoleReconcilesPermissionsForExistingRole()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);

        var result = await new AccessAdministrationController(db, fixture.Context).UpdateRole(
            fixture.OrganizationId,
            fixture.StaffRoleId,
            new UpdateOrganizationRoleRequest(
                "Operations lead",
                [
                    "branches.teller-sessions.transfer",
                    "branches.teller-cash-transactions.record",
                    "branches.teller-cash-transactions.approve",
                    "customers.read",
                    "members.read",
                    "deposit-accounts.read",
                    "deposit-accounts.open",
                    "deposit-accounts.approve"
                ]),
            CancellationToken.None);

        var role = Assert.IsType<OrganizationRole>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal("Operations lead", role.Name);
        Assert.Equal(
            [
                "branches.teller-cash-transactions.approve",
                "branches.teller-cash-transactions.record",
                "branches.teller-sessions.transfer",
                "customers.read",
                "deposit-accounts.approve",
                "deposit-accounts.open",
                "deposit-accounts.read",
                "members.read"
            ],
            role.Permissions.Select(x => x.PermissionCode).Order().ToArray());
        Assert.Equal(fixture.StaffRoleId, await db.OrganizationUserAssignments
            .Where(x => x.UserId == fixture.UserId)
            .Select(x => x.RoleId)
            .SingleAsync());
    }

    [Fact]
    public async Task UpdateAssignmentChangesRoleAndCanDisableOrganizationAccess()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var controller = new AccessAdministrationController(db, fixture.Context);

        var result = await controller.UpdateAssignment(
            fixture.OrganizationId,
            fixture.UserId,
            new UpdateOrganizationUserAssignmentRequest(fixture.AlternateRoleId, false),
            CancellationToken.None);

        var assignment = Assert.IsType<OrganizationStaffAssignmentResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(fixture.AlternateRoleId, assignment.RoleId);
        Assert.Equal("AUDITOR", assignment.RoleCode);
        Assert.False(assignment.IsActive);
        Assert.False(await db.OrganizationUserAssignments
            .Where(x => x.UserId == fixture.UserId)
            .Select(x => x.IsActive)
            .SingleAsync());
    }

    [Fact]
    public async Task UpdateAssignmentCannotGrantAccessToAnUnverifiedUser()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var user = await db.Users.SingleAsync(x => x.Id == fixture.UserId);
        user.EmailConfirmed = false;
        await db.SaveChangesAsync();

        var result = await new AccessAdministrationController(db, fixture.Context).UpdateAssignment(
            fixture.OrganizationId,
            fixture.UserId,
            new UpdateOrganizationUserAssignmentRequest(fixture.StaffRoleId, true),
            CancellationToken.None);

        Assert.Equal(
            "Only active users with verified email addresses can be given organization access.",
            Assert.IsType<ConflictObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task AddExistingStaffCreatesAssignmentForVerifiedUser()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var existingUser = new CredoraUser
        {
            Id = Guid.NewGuid(),
            UserName = "existing@example.test",
            NormalizedUserName = "EXISTING@EXAMPLE.TEST",
            Email = "existing@example.test",
            NormalizedEmail = "EXISTING@EXAMPLE.TEST",
            DisplayName = "Existing Staff",
            IsActive = true,
            EmailConfirmed = true
        };
        db.Users.Add(existingUser);
        await db.SaveChangesAsync();

        var result = await new AccessAdministrationController(db, fixture.Context).AddExistingStaff(
            fixture.OrganizationId,
            new AddExistingOrganizationStaffRequest(
                "existing@example.test",
                fixture.AlternateRoleId),
            CancellationToken.None);

        var assignment = Assert.IsType<OrganizationStaffAssignmentResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(existingUser.Id, assignment.UserId);
        Assert.Equal(fixture.AlternateRoleId, assignment.RoleId);
        Assert.True(assignment.IsActive);
        Assert.True(await db.OrganizationUserAssignments.AnyAsync(
            x => x.OrganizationId == fixture.OrganizationId &&
                 x.UserId == existingUser.Id &&
                 x.RoleId == fixture.AlternateRoleId));
    }

    [Fact]
    public async Task AddExistingStaffRejectsDuplicateAssignment()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);

        var result = await new AccessAdministrationController(db, fixture.Context).AddExistingStaff(
            fixture.OrganizationId,
            new AddExistingOrganizationStaffRequest(
                "staff@example.test",
                fixture.AlternateRoleId),
            CancellationToken.None);

        Assert.Equal(
            "This staff member already has an assignment in the organization.",
            Assert.IsType<ConflictObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task OrganizationCreationCreatesFullPermissionOwnerAndStoresSeatLimit()
    {
        var context = new RequestOrganizationContext();
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDbContext(options, context);

        var result = await new OrganizationsController(db, context).Create(
            new CreateOrganizationRequest(
                "COOP-1",
                "Cooperative One",
                null,
                null,
                null,
                null,
                "BDT",
                7),
            CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(result.Result);
        var organization = await db.Organizations.SingleAsync();
        var defaultBranch = await db.Branches.SingleAsync(x => x.OrganizationId == organization.Id);
        var ownerRole = await db.OrganizationRoles
            .Include(x => x.Permissions)
            .SingleAsync(x => x.OrganizationId == organization.Id && x.Code == "OWNER");
        Assert.Equal(7, organization.StaffSeatLimit);
        Assert.Equal("MAIN", defaultBranch.Code);
        Assert.Equal("Main Branch", defaultBranch.Name);
        Assert.True(defaultBranch.IsActive);
        Assert.Equal("Organization Owner", ownerRole.Name);
        Assert.Equal(
            OrganizationPermissionCatalog.All.Order().ToArray(),
            ownerRole.Permissions.Select(x => x.PermissionCode).Order().ToArray());

        var defaultRoles = await db.OrganizationRoles
            .Include(x => x.Permissions)
            .Where(x => x.OrganizationId == organization.Id && x.Code != "OWNER")
            .ToListAsync();
        Assert.Equal(
            DefaultOrganizationRoleCatalog.All.Select(x => x.Code).Order().ToArray(),
            defaultRoles.Select(x => x.Code).Order().ToArray());
        foreach (var template in DefaultOrganizationRoleCatalog.All)
        {
            Assert.All(template.Permissions, permission =>
                Assert.True(OrganizationPermissionCatalog.IsAllowed(permission), permission));
            var role = Assert.Single(defaultRoles, x => x.Code == template.Code);
            Assert.Equal(template.Name, role.Name);
            Assert.Equal(
                template.Permissions.Order().ToArray(),
                role.Permissions.Select(x => x.PermissionCode).Order().ToArray());
            Assert.DoesNotContain(
                PermissionCodes.OrganizationStaffManage,
                role.Permissions.Select(x => x.PermissionCode));
        }

        var permissionsByRole = defaultRoles.ToDictionary(
            role => role.Code,
            role => role.Permissions.Select(permission => permission.PermissionCode).ToHashSet());
        Assert.Contains(PermissionCodes.TellerSessionsTransfer, permissionsByRole["BRANCH_MANAGER"]);
        Assert.Contains(PermissionCodes.PaymentsRead, permissionsByRole["TELLER_CASHIER"]);
        Assert.Contains(PermissionCodes.PaymentsRecord, permissionsByRole["TELLER_CASHIER"]);
        Assert.Contains(
            PermissionCodes.LoanApplicationRecordRepaymentSchedule,
            permissionsByRole["LOAN_OFFICER"]);
        Assert.Contains(
            PermissionCodes.LoanApplicationRecordDisbursement,
            permissionsByRole["LOAN_OFFICER"]);
        Assert.Contains(
            PermissionCodes.LoanApplicationRecordRestructuringRequest,
            permissionsByRole["LOAN_OFFICER"]);
        Assert.Contains(
            PermissionCodes.ChartOfAccountsRead,
            permissionsByRole["CREDIT_ANALYST"]);
        Assert.Contains(PermissionCodes.ReportExport, permissionsByRole["READ_ONLY_AUDITOR"]);
        Assert.DoesNotContain(PermissionCodes.PaymentsConfirm, permissionsByRole["TELLER_CASHIER"]);
        Assert.DoesNotContain(PermissionCodes.JournalVouchersPost, permissionsByRole["ACCOUNTANT"]);
        Assert.DoesNotContain(PermissionCodes.HRPayrollApprove, permissionsByRole["HR_OFFICER"]);

        var restrictedPermissions = new[]
        {
            PermissionCodes.TellerCashTransactionsApprove,
            PermissionCodes.MembershipSubscriptionApprove,
            PermissionCodes.MembershipFinalApprove,
            PermissionCodes.DepositAccountApprove,
            PermissionCodes.LoanApplicationApprove,
            PermissionCodes.LoanApplicationSanction,
            PermissionCodes.LoanApplicationConfirmRepayment,
            PermissionCodes.JournalVouchersPost,
            PermissionCodes.AccountingPeriodsClose,
            PermissionCodes.PaymentsConfirm,
            PermissionCodes.HRPayrollApprove
        };
        Assert.DoesNotContain(
            defaultRoles.SelectMany(x => x.Permissions),
            x => restrictedPermissions.Contains(x.PermissionCode));
    }

    [Fact]
    public async Task OrganizationCreationSeedsCooperativeChartOfAccounts()
    {
        var context = new RequestOrganizationContext();
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDbContext(options, context);

        var result = await new OrganizationsController(db, context).Create(
            new CreateOrganizationRequest(
                "COOP-CHART",
                "Cooperative Chart",
                null,
                null,
                null,
                null,
                "BDT",
                10),
            CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(result.Result);
        var organization = await db.Organizations.SingleAsync();
        var accounts = await db.ChartOfAccounts
            .Where(account => account.OrganizationId == organization.Id)
            .ToDictionaryAsync(account => account.Code);

        Assert.Equal(
            DefaultChartOfAccountsCatalog.All.Select(account => account.Code).Order().ToArray(),
            accounts.Keys.Order().ToArray());
        foreach (var template in DefaultChartOfAccountsCatalog.All)
        {
            var account = accounts[template.Code];
            Assert.Equal(template.Name, account.Name);
            Assert.Equal(template.AccountType, account.AccountType);
            Assert.Equal(template.NormalBalance, account.NormalBalance);
            Assert.Equal(template.AllowDirectPosting, account.AllowDirectPosting);
            Assert.Equal(
                template.ParentCode is null ? null : accounts[template.ParentCode].Id,
                account.ParentAccountId);
        }
    }

    [Fact]
    public async Task PlatformAdministratorCanSetOwnerPermissionsForOneOrganization()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var otherOrganizationId = Guid.NewGuid();
        fixture.Context.SetOrganization(otherOrganizationId);
        db.Organizations.Add(new Organization
        {
            Id = otherOrganizationId,
            Code = $"ORG-{otherOrganizationId:N}",
            Name = "Another organization",
            CurrencyCode = "BDT"
        });
        db.OrganizationRoles.Add(OrganizationPermissionCatalog.CreateOwnerRole(otherOrganizationId));
        await db.SaveChangesAsync();
        fixture.Context.SetOrganization(fixture.OrganizationId);

        var controller = new OrganizationsController(db, fixture.Context);
        var result = await controller.UpdateOwnerPermissions(
            fixture.OrganizationId,
            new UpdateOrganizationOwnerPermissionsRequest(
                ["organization.staff.manage", "customers.read"]),
            CancellationToken.None);

        Assert.Equal(
            ["customers.read", "organization.staff.manage"],
            Assert.IsType<string[]>(Assert.IsType<OkObjectResult>(result.Result).Value));
        var ownerRole = await db.OrganizationRoles
            .Include(x => x.Permissions)
            .SingleAsync(x => x.OrganizationId == fixture.OrganizationId && x.Code == "OWNER");
        Assert.Equal(
            ["customers.read", "organization.staff.manage"],
            ownerRole.Permissions.Select(x => x.PermissionCode).Order().ToArray());
        var otherOwnerRole = await db.OrganizationRoles.IgnoreQueryFilters()
            .Include(x => x.Permissions)
            .SingleAsync(x => x.OrganizationId == otherOrganizationId && x.Code == "OWNER");
        Assert.Equal(
            OrganizationPermissionCatalog.All.Order().ToArray(),
            otherOwnerRole.Permissions.Select(x => x.PermissionCode).Order().ToArray());

        var getResult = await controller.GetOwnerPermissions(fixture.OrganizationId, CancellationToken.None);
        Assert.Equal(
            ["customers.read", "organization.staff.manage"],
            Assert.IsType<string[]>(Assert.IsType<OkObjectResult>(getResult.Result).Value));
    }

    [Fact]
    public async Task PlatformAdministratorCanAddExistingOwner()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var existingUser = new CredoraUser
        {
            Id = Guid.NewGuid(),
            UserName = "existing-owner@example.test",
            NormalizedUserName = "EXISTING-OWNER@EXAMPLE.TEST",
            Email = "existing-owner@example.test",
            NormalizedEmail = "EXISTING-OWNER@EXAMPLE.TEST",
            DisplayName = "Existing Owner",
            IsActive = true,
            EmailConfirmed = true
        };
        db.Users.Add(existingUser);
        await db.SaveChangesAsync();

        var result = await new OrganizationsController(db, fixture.Context).AddExistingOwner(
            fixture.OrganizationId,
            new AddExistingOrganizationOwnerRequest("existing-owner@example.test"),
            CancellationToken.None);

        var assignment = Assert.IsType<OrganizationStaffAssignmentResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(existingUser.Id, assignment.UserId);
        Assert.Equal("OWNER", assignment.RoleCode);
        Assert.True(await db.OrganizationUserAssignments.IgnoreQueryFilters()
            .AnyAsync(x =>
                x.OrganizationId == fixture.OrganizationId &&
                x.UserId == existingUser.Id &&
                x.Role.Code == "OWNER"));
    }

    [Fact]
    public async Task AddExistingOwnerRejectsDuplicateOrganizationAssignment()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);

        var result = await new OrganizationsController(db, fixture.Context).AddExistingOwner(
            fixture.OrganizationId,
            new AddExistingOrganizationOwnerRequest("staff@example.test"),
            CancellationToken.None);

        Assert.Equal(
            "This staff member already has an assignment in the organization.",
            Assert.IsType<ConflictObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task UpdateOwnerPermissionsRejectsUnknownPermissions()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);

        var result = await new OrganizationsController(db, fixture.Context).UpdateOwnerPermissions(
            fixture.OrganizationId,
            new UpdateOrganizationOwnerPermissionsRequest(["not.a.permission"]),
            CancellationToken.None);

        Assert.Equal(
            "One or more permissions are invalid or duplicated.",
            Assert.IsType<BadRequestObjectResult>(result.Result).Value);
        Assert.False(await db.OrganizationRoles.AnyAsync(
            x => x.OrganizationId == fixture.OrganizationId && x.Code == "OWNER"));
    }

    [Fact]
    public async Task StaffSeatCapacityReservesPendingInvitesAndReleasesExpiredInvites()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var organization = await db.Organizations.SingleAsync();
        organization.StaffSeatLimit = 3;
        db.OrganizationInvitations.AddRange(
            new OrganizationInvitation
            {
                OrganizationId = fixture.OrganizationId,
                RoleId = fixture.StaffRoleId,
                Email = "pending@example.test",
                NormalizedEmail = "PENDING@EXAMPLE.TEST",
                DisplayName = "Pending Invite",
                TokenHash = "pending",
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
            },
            new OrganizationInvitation
            {
                OrganizationId = fixture.OrganizationId,
                RoleId = fixture.StaffRoleId,
                Email = "expired@example.test",
                NormalizedEmail = "EXPIRED@EXAMPLE.TEST",
                DisplayName = "Expired Invite",
                TokenHash = "expired",
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(-1)
            });
        await db.SaveChangesAsync();

        var capacity = await OrganizationStaffSeatCapacity.GetAsync(
            db, fixture.OrganizationId, DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.NotNull(capacity);
        Assert.Equal(3, capacity.StaffSeatLimit);
        Assert.Equal(2, capacity.OccupiedSeats);
        Assert.Equal(1, capacity.AvailableSeats);
    }

    private static async Task<AccessFixture> CreateFixtureAsync()
    {
        var organizationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var context = new RequestOrganizationContext();
        context.SetOrganization(organizationId);
        context.SetActor(Guid.NewGuid());
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = CreateDbContext(options, context);
        var staffRole = new OrganizationRole
        {
            OrganizationId = organizationId,
            Code = "STAFF",
            Name = "Staff",
            Permissions =
            [
                new OrganizationRolePermission
                {
                    OrganizationId = organizationId,
                    PermissionCode = "customers.read"
                }
            ]
        };
        var alternateRole = new OrganizationRole
        {
            OrganizationId = organizationId,
            Code = "AUDITOR",
            Name = "Auditor"
        };
        var user = new CredoraUser
        {
            Id = userId,
            UserName = "staff@example.test",
            NormalizedUserName = "STAFF@EXAMPLE.TEST",
            Email = "staff@example.test",
            NormalizedEmail = "STAFF@EXAMPLE.TEST",
            DisplayName = "Test Staff",
            IsActive = true,
            EmailConfirmed = true
        };
        db.Organizations.Add(new Organization
        {
            Id = organizationId,
            Code = $"ORG-{organizationId:N}",
            Name = "Access test organization",
            CurrencyCode = "BDT"
        });
        db.OrganizationRoles.AddRange(staffRole, alternateRole);
        db.Users.Add(user);
        db.OrganizationUserAssignments.Add(new OrganizationUserAssignment
        {
            UserId = userId,
            OrganizationId = organizationId,
            RoleId = staffRole.Id,
            User = user,
            Role = staffRole,
            IsActive = true
        });
        await db.SaveChangesAsync();

        return new AccessFixture(options, context, organizationId, userId, staffRole.Id, alternateRole.Id);
    }

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        RequestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private sealed record AccessFixture(
        DbContextOptions<CredoraDbContext> Options,
        RequestOrganizationContext Context,
        Guid OrganizationId,
        Guid UserId,
        Guid StaffRoleId,
        Guid AlternateRoleId);
}
