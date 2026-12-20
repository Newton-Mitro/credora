using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Api.Authorization;
using Credora.Api.Accounting;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Credora.Domain.Organizations;
using Credora.Domain.Accounting;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class AccessAdministrationTests
{
    [Fact]
    public void StaffInvitationRequestsValidateEmailNameAndRoleOnTheServer()
    {
        var staffInvitation = new CreateOrganizationInvitationRequest("", "A", Guid.Empty);
        var staffValidationResults = new List<ValidationResult>();

        var isStaffInvitationValid = Validator.TryValidateObject(
            staffInvitation,
            new ValidationContext(staffInvitation),
            staffValidationResults,
            validateAllProperties: true);

        Assert.False(isStaffInvitationValid);
        Assert.Contains(
            staffValidationResults,
            result => result.ErrorMessage == "Select an organization role." &&
                      result.MemberNames.Contains(nameof(staffInvitation.RoleId)));

        var missingStaffRoles = new AddExistingOrganizationStaffRequest("staff@example.com");
        var roleValidationResults = new List<ValidationResult>();
        var isExistingStaffRequestValid = Validator.TryValidateObject(
            missingStaffRoles,
            new ValidationContext(missingStaffRoles),
            roleValidationResults,
            validateAllProperties: true);

        Assert.False(isExistingStaffRequestValid);
        Assert.Contains(
            roleValidationResults,
            result => result.ErrorMessage == "Select at least one organization role." &&
                      result.MemberNames.Contains(nameof(missingStaffRoles.RoleIds)));
    }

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
    public async Task GetAssignmentsReturnsFilteredServerPagesWithStableOrdering()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var role = await db.OrganizationRoles.SingleAsync(x => x.Id == fixture.StaffRoleId);
        var additionalStaff = new[]
        {
            new CredoraUser
            {
                Id = Guid.NewGuid(),
                UserName = "alice@example.test",
                NormalizedUserName = "ALICE@EXAMPLE.TEST",
                Email = "alice@example.test",
                NormalizedEmail = "ALICE@EXAMPLE.TEST",
                DisplayName = "Alice Staff",
                IsActive = true,
                EmailConfirmed = true
            },
            new CredoraUser
            {
                Id = Guid.NewGuid(),
                UserName = "zoe@example.test",
                NormalizedUserName = "ZOE@EXAMPLE.TEST",
                Email = "zoe@example.test",
                NormalizedEmail = "ZOE@EXAMPLE.TEST",
                DisplayName = "Zoe Staff",
                IsActive = true,
                EmailConfirmed = true
            }
        };
        db.Users.AddRange(additionalStaff);
        db.OrganizationUserAssignments.AddRange(additionalStaff.Select(user =>
            new OrganizationUserAssignment
            {
                UserId = user.Id,
                OrganizationId = fixture.OrganizationId,
                RoleId = role.Id,
                User = user,
                Role = role,
                IsActive = true
            }));
        await db.SaveChangesAsync();

        var controller = new AccessAdministrationController(db, fixture.Context);
        var firstPageResult = await controller.GetAssignments(
            fixture.OrganizationId,
            new PaginationQuery { Page = 1, PageSize = 1 },
            CancellationToken.None);
        var secondPageResult = await controller.GetAssignments(
            fixture.OrganizationId,
            new PaginationQuery { Page = 2, PageSize = 1 },
            CancellationToken.None);
        var searchedResult = await controller.GetAssignments(
            fixture.OrganizationId,
            new PaginationQuery { Search = "zoe staff" },
            CancellationToken.None);

        var firstPage = Assert.IsType<PagedResponse<OrganizationStaffAssignmentResponse>>(
            Assert.IsType<OkObjectResult>(firstPageResult.Result).Value);
        var secondPage = Assert.IsType<PagedResponse<OrganizationStaffAssignmentResponse>>(
            Assert.IsType<OkObjectResult>(secondPageResult.Result).Value);
        var searchedPage = Assert.IsType<PagedResponse<OrganizationStaffAssignmentResponse>>(
            Assert.IsType<OkObjectResult>(searchedResult.Result).Value);
        Assert.Equal(3, firstPage.TotalCount);
        Assert.Equal("Alice Staff", Assert.Single(firstPage.Items).DisplayName);
        Assert.Equal("Test Staff", Assert.Single(secondPage.Items).DisplayName);
        Assert.Equal(1, searchedPage.TotalCount);
        Assert.Equal("Zoe Staff", Assert.Single(searchedPage.Items).DisplayName);
    }

    [Fact]
    public async Task GetAssignmentsRejectsInvalidPagination()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);

        var result = await new AccessAdministrationController(db, fixture.Context).GetAssignments(
            fixture.OrganizationId,
            new PaginationQuery { Page = 0 },
            CancellationToken.None);

        Assert.Equal(
            PaginationQuery.InvalidMessage,
            Assert.IsType<BadRequestObjectResult>(result.Result).Value);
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
    public async Task UpdateAssignmentCanAssignMultipleRolesToOneBranchScopedStaffMember()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var branch = new Branch
        {
            OrganizationId = fixture.OrganizationId,
            Code = "NORTH",
            Name = "North Branch"
        };
        db.Branches.Add(branch);
        await db.SaveChangesAsync();

        var result = await new AccessAdministrationController(db, fixture.Context).UpdateAssignment(
            fixture.OrganizationId,
            fixture.UserId,
            new UpdateOrganizationUserAssignmentRequest(
                null,
                true,
                branch.Id,
                RoleIds: [fixture.AlternateRoleId, fixture.StaffRoleId]),
            CancellationToken.None);

        var assignment = Assert.IsType<OrganizationStaffAssignmentResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(fixture.AlternateRoleId, assignment.RoleId);
        Assert.Equal(
            [fixture.AlternateRoleId, fixture.StaffRoleId],
            assignment.RoleIds);
        Assert.Equal(branch.Id, assignment.BranchId);
        Assert.Equal(
            ["AUDITOR", "STAFF"],
            assignment.Roles.Select(role => role.Code).ToArray());
        Assert.Equal(
            [fixture.AlternateRoleId, fixture.StaffRoleId],
            await db.OrganizationUserAssignmentRoles
                .Where(x => x.UserId == fixture.UserId)
                .OrderBy(x => x.RoleId == fixture.AlternateRoleId ? 0 : 1)
                .Select(x => x.RoleId)
                .ToArrayAsync());
        Assert.True(await db.OrganizationUserAssignments.AnyAsync(
            x => x.UserId == fixture.UserId && x.OrganizationId == fixture.OrganizationId));
    }

    [Fact]
    public async Task UpdateAssignmentCannotCombineOwnerRoleWithStaffRoles()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var ownerRole = OrganizationPermissionCatalog.CreateOwnerRole(fixture.OrganizationId);
        var existingAssignment = await db.OrganizationUserAssignments
            .Include(x => x.RoleAssignments)
            .SingleAsync(x => x.UserId == fixture.UserId);
        db.OrganizationRoles.Add(ownerRole);
        existingAssignment.RoleId = ownerRole.Id;
        existingAssignment.Role = ownerRole;
        existingAssignment.RoleAssignments =
        [
            new OrganizationUserAssignmentRole
            {
                UserId = fixture.UserId,
                OrganizationId = fixture.OrganizationId,
                RoleId = ownerRole.Id,
                Assignment = existingAssignment,
                Role = ownerRole
            }
        ];
        await db.SaveChangesAsync();

        var result = await new AccessAdministrationController(db, fixture.Context).UpdateAssignment(
            fixture.OrganizationId,
            fixture.UserId,
            new UpdateOrganizationUserAssignmentRequest(
                null,
                true,
                RoleIds: [ownerRole.Id, fixture.StaffRoleId]),
            CancellationToken.None);

        Assert.Equal(
            "The organization owner role and access status are managed by the platform.",
            Assert.IsType<ConflictObjectResult>(result.Result).Value);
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
    public async Task AddExistingStaffCanReceiveMultipleRoles()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var existingUser = new CredoraUser
        {
            Id = Guid.NewGuid(),
            UserName = "multi-role@example.test",
            NormalizedUserName = "MULTI-ROLE@EXAMPLE.TEST",
            Email = "multi-role@example.test",
            NormalizedEmail = "MULTI-ROLE@EXAMPLE.TEST",
            DisplayName = "Multi Role Staff",
            IsActive = true,
            EmailConfirmed = true
        };
        db.Users.Add(existingUser);
        await db.SaveChangesAsync();

        var result = await new AccessAdministrationController(db, fixture.Context).AddExistingStaff(
            fixture.OrganizationId,
            new AddExistingOrganizationStaffRequest(
                "multi-role@example.test",
                RoleIds: [fixture.StaffRoleId, fixture.AlternateRoleId]),
            CancellationToken.None);

        var assignment = Assert.IsType<OrganizationStaffAssignmentResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal([fixture.StaffRoleId, fixture.AlternateRoleId], assignment.RoleIds);
        Assert.Equal(2, await db.OrganizationUserAssignmentRoles.CountAsync(
            x => x.UserId == existingUser.Id && x.OrganizationId == fixture.OrganizationId));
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

        var error = Assert.IsType<ValidationProblemDetails>(Assert.IsType<ObjectResult>(result.Result).Value);
        Assert.Equal(
            "This staff member already has access to the organization.",
            Assert.Single(error.Errors[nameof(AddExistingOrganizationStaffRequest.Email)]));
        Assert.Equal(StatusCodes.Status409Conflict, error.Status);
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

        var makerPermissions = permissionsByRole["MAKER"];
        var checkerPermissions = permissionsByRole["CHECKER"];
        Assert.Contains(PermissionCodes.LoanApplicationDisbursementRequest, makerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationLifecycleRequest, makerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationRepaymentReversalRequest, makerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationChargeReversalRequest, makerPermissions);
        Assert.Contains(PermissionCodes.InventoryPurchaseOrderRecord, makerPermissions);
        Assert.Contains(PermissionCodes.InventoryStockMovementRecord, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationApproveDisbursement, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationApproveLifecycleAction, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationApproveRepaymentReversal, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationApproveChargeReversal, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.InventoryPurchaseOrderApprove, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.InventoryStockMovementApprove, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.CustomerVerify, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.MembershipReview, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.MembershipSubscriptionApprove, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.MembershipFinalApprove, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.DepositAccountApprove, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.TellerCashTransactionsApprove, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationAssess, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationApprove, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationSanction, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationConfirmRepayment, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationAssessRestructuringRequest, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationApproveRestructuring, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.PaymentsConfirm, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.JournalVouchersPost, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.AccountingPeriodsClose, makerPermissions);
        Assert.DoesNotContain(PermissionCodes.HRPayrollApprove, makerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationApproveDisbursement, checkerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationApproveLifecycleAction, checkerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationApproveRepaymentReversal, checkerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationApproveChargeReversal, checkerPermissions);
        Assert.Contains(PermissionCodes.InventoryPurchaseOrderApprove, checkerPermissions);
        Assert.Contains(PermissionCodes.InventoryStockMovementApprove, checkerPermissions);
        Assert.Contains(PermissionCodes.CustomerVerify, checkerPermissions);
        Assert.Contains(PermissionCodes.MembershipReview, checkerPermissions);
        Assert.Contains(PermissionCodes.MembershipSubscriptionApprove, checkerPermissions);
        Assert.Contains(PermissionCodes.MembershipFinalApprove, checkerPermissions);
        Assert.Contains(PermissionCodes.DepositAccountApprove, checkerPermissions);
        Assert.Contains(PermissionCodes.TellerCashTransactionsApprove, checkerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationAssess, checkerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationApprove, checkerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationSanction, checkerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationConfirmRepayment, checkerPermissions);
        Assert.Contains(PermissionCodes.LoanApplicationApproveRestructuring, checkerPermissions);
        Assert.Contains(PermissionCodes.PaymentsConfirm, checkerPermissions);
        Assert.Contains(PermissionCodes.JournalVouchersPost, checkerPermissions);
        Assert.Contains(PermissionCodes.HRPayrollApprove, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationDisbursementRequest, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationLifecycleRequest, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationRepaymentReversalRequest, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationChargeReversalRequest, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.InventoryPurchaseOrderRecord, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.InventoryStockMovementRecord, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.CustomerCreate, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.MembershipApply, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.MembershipSubscriptionRecord, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.DepositAccountOpen, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.TellerCashTransactionsRecord, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationSubmit, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationManageLifecycle, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationReverseRepayment, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.LoanApplicationReverseCharge, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.PaymentsRecord, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.JournalVouchersManage, checkerPermissions);
        Assert.DoesNotContain(PermissionCodes.HRPayrollManage, checkerPermissions);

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
            defaultRoles.Where(x => x.Code is not ("MAKER" or "CHECKER")).SelectMany(x => x.Permissions),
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

        var error = Assert.IsType<ValidationProblemDetails>(Assert.IsType<ObjectResult>(result.Result).Value);
        Assert.Equal(
            "This staff member already has access to the organization.",
            Assert.Single(error.Errors[nameof(AddExistingOrganizationOwnerRequest.Email)]));
        Assert.Equal(StatusCodes.Status409Conflict, error.Status);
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
