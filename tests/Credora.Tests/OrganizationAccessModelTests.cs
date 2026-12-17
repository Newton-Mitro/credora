using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.Common;
using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Memberships;
using Credora.Domain.Loans;
using Credora.Domain.Organizations;
using Credora.Domain.Shares;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Credora.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class OrganizationAccessModelTests
{
    [Fact]
    public void MemberAndApplicationCustomerForeignKeysIncludeOrganizationId()
    {
        using var db = CreateContext();

        AssertCompositeCustomerForeignKey<Member>(db);
        AssertCompositeCustomerForeignKey<MembershipApplication>(db);
        AssertCompositeCustomerForeignKey<CustomerKycReview>(db);
        AssertCompositeCustomerForeignKey<CustomerDocument>(db);
        AssertCompositeCustomerForeignKey<CustomerRelatedParty>(db);
        AssertCompositeCustomerForeignKey<CustomerActivity>(db);
    }

    [Fact]
    public void OrganizationAssignmentRoleForeignKeyIncludesOrganizationId()
    {
        using var db = CreateContext();

        var foreignKey = db.Model.FindEntityType(typeof(OrganizationUserAssignment))!
            .GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(OrganizationRole));

        Assert.Equal(
            new[] { nameof(OrganizationUserAssignment.RoleId), nameof(OrganizationUserAssignment.OrganizationId) },
            foreignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(OrganizationRole.Id), nameof(OrganizationRole.OrganizationId) },
            foreignKey.PrincipalKey.Properties.Select(x => x.Name));
    }

    [Fact]
    public void OrganizationRolePermissionForeignKeyIncludesOrganizationId()
    {
        using var db = CreateContext();

        var foreignKey = db.Model.FindEntityType(typeof(OrganizationRolePermission))!
            .GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(OrganizationRole));

        Assert.Equal(
            new[] { nameof(OrganizationRolePermission.RoleId), nameof(OrganizationRolePermission.OrganizationId) },
            foreignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(OrganizationRole.Id), nameof(OrganizationRole.OrganizationId) },
            foreignKey.PrincipalKey.Properties.Select(x => x.Name));
    }

    [Fact]
    public void OrganizationOwnedBusinessEntitiesHaveOrganizationFilters()
    {
        using var db = CreateContext();

        foreach (var type in new[]
                 {
                     typeof(Customer),
                     typeof(CustomerAddress),
                     typeof(CustomerKycReview),
                     typeof(CustomerDocument),
                     typeof(CustomerActivity),
                     typeof(CustomerRelatedParty),
                     typeof(Branch),
                     typeof(Member),
                     typeof(MembershipApplication),
                     typeof(ShareProduct),
                     typeof(DepositProduct),
                     typeof(LoanProduct),
                     typeof(LoanApplication),
                     typeof(LoanEligibilityAssessment),
                     typeof(LoanApplicationApproval),
                     typeof(LoanApplicationGuarantor),
                     typeof(LoanApplicationCollateral),
                     typeof(LoanApplicationSanction),
                     typeof(LoanApplicationDisbursementRecord),
                     typeof(LoanApplicationRepaymentSchedule),
                     typeof(LoanApplicationRepaymentInstallment),
                     typeof(LoanApplicationRepaymentEntry),
                     typeof(LoanApplicationRepaymentReceiptConfirmation),
                     typeof(LoanApplicationRestructuringRequest),
                     typeof(LoanApplicationRestructuringAssessment),
                     typeof(OrganizationRole),
                     typeof(OrganizationRolePermission),
                     typeof(OrganizationUserAssignment)
                 })
        {
            Assert.NotEmpty(db.Model.FindEntityType(type)!.GetDeclaredQueryFilters());
        }
    }

    [Fact]
    public void ShareProductIsOrganizationScopedAndUsesConfiguredMoneyPrecision()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(ShareProduct))!;
        var foreignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(Organization));
        var unitValue = entity.FindProperty(nameof(ShareProduct.UnitValue))!;
        var uniqueIndex = entity.GetIndexes().Single(x =>
            x.IsUnique && x.Properties.Any(property => property.Name == nameof(ShareProduct.Code)));

        Assert.Contains(nameof(ShareProduct.OrganizationId), foreignKey.Properties.Select(x => x.Name));
        Assert.Equal(18, unitValue.GetPrecision());
        Assert.Equal(4, unitValue.GetScale());
        Assert.Equal(
            new[] { nameof(ShareProduct.OrganizationId), nameof(ShareProduct.Code) },
            uniqueIndex.Properties.Select(x => x.Name));
    }

    [Fact]
    public void DepositProductIsOrganizationScopedAndStoresTypeAsText()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(DepositProduct))!;
        var foreignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(Organization));
        var type = entity.FindProperty(nameof(DepositProduct.Type))!;
        var uniqueIndex = entity.GetIndexes().Single(x => x.IsUnique);

        Assert.Contains(nameof(DepositProduct.OrganizationId), foreignKey.Properties.Select(x => x.Name));
        Assert.Equal(typeof(string), type.GetProviderClrType());
        Assert.Equal(
            new[] { nameof(DepositProduct.OrganizationId), nameof(DepositProduct.Code) },
            uniqueIndex.Properties.Select(x => x.Name));
    }

    [Fact]
    public void LoanProductIsOrganizationScopedAndStoresTypeAsText()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanProduct))!;
        var foreignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(Organization));
        var type = entity.FindProperty(nameof(LoanProduct.Type))!;
        var uniqueIndex = entity.GetIndexes().Single(x =>
            x.IsUnique && x.Properties.Any(property => property.Name == nameof(LoanProduct.Code)));

        Assert.Contains(nameof(LoanProduct.OrganizationId), foreignKey.Properties.Select(x => x.Name));
        Assert.Equal(typeof(string), type.GetProviderClrType());
        Assert.Equal(
            new[] { nameof(LoanProduct.OrganizationId), nameof(LoanProduct.Code) },
            uniqueIndex.Properties.Select(x => x.Name));
    }

    [Fact]
    public void LoanProductReceivableAccountIsOrganizationScoped()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanProduct))!;
        var accountForeignKey = entity.GetForeignKeys()
            .Single(x =>
                x.PrincipalEntityType.ClrType == typeof(ChartOfAccount) &&
                x.Properties.Any(property => property.Name == nameof(LoanProduct.LoanReceivableAccountId)));

        Assert.Equal(
            new[] { nameof(LoanProduct.LoanReceivableAccountId), nameof(LoanProduct.OrganizationId) },
            accountForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(ChartOfAccount.Id), nameof(ChartOfAccount.OrganizationId) },
            accountForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.True(accountForeignKey.Properties[0].IsNullable);
        Assert.Equal(DeleteBehavior.Restrict, accountForeignKey.DeleteBehavior);
    }

    [Fact]
    public void LoanDisbursementRequestIsOrganizationScopedAndReferencesLedgerAndTellerRecords()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanApplicationDisbursementRequest))!;
        var applicationForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplication));
        var accountForeignKeys = entity.GetForeignKeys()
            .Where(x => x.PrincipalEntityType.ClrType == typeof(ChartOfAccount))
            .ToArray();
        var tellerSessionForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(TellerSession));
        var journalPostingForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(JournalPosting));
        var amount = entity.FindProperty(nameof(LoanApplicationDisbursementRequest.Amount))!;
        var status = entity.FindProperty(nameof(LoanApplicationDisbursementRequest.Status))!;
        var pendingApplicationIndex = entity.GetIndexes().Single(x =>
            x.IsUnique &&
            x.Properties.Select(property => property.Name)
                .SequenceEqual(new[]
                {
                    nameof(LoanApplicationDisbursementRequest.OrganizationId),
                    nameof(LoanApplicationDisbursementRequest.LoanApplicationId)
                }));

        Assert.Equal(
            new[]
            {
                nameof(LoanApplicationDisbursementRequest.LoanApplicationId),
                nameof(LoanApplicationDisbursementRequest.OrganizationId)
            },
            applicationForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(2, accountForeignKeys.Length);
        Assert.All(accountForeignKeys, foreignKey =>
        {
            Assert.Equal(
                new[]
                {
                    foreignKey.Properties[0].Name,
                    nameof(LoanApplicationDisbursementRequest.OrganizationId)
                },
                foreignKey.Properties.Select(x => x.Name));
            Assert.Equal(
                new[] { nameof(ChartOfAccount.Id), nameof(ChartOfAccount.OrganizationId) },
                foreignKey.PrincipalKey.Properties.Select(x => x.Name));
        });
        Assert.Contains(nameof(LoanApplicationDisbursementRequest.OrganizationId),
            tellerSessionForeignKey.Properties.Select(x => x.Name));
        Assert.Contains(nameof(LoanApplicationDisbursementRequest.OrganizationId),
            journalPostingForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(18, amount.GetPrecision());
        Assert.Equal(4, amount.GetScale());
        Assert.Equal(typeof(string), status.GetProviderClrType());
        Assert.Contains("Pending", pendingApplicationIndex.GetFilter());
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void LoanApplicationIsOrganizationScopedAndStoresRequestedAmountPrecisely()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanApplication))!;
        var customerForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(Customer));
        var productForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanProduct));
        var amount = entity.FindProperty(nameof(LoanApplication.RequestedAmount))!;
        var status = entity.FindProperty(nameof(LoanApplication.Status))!;
        var revision = entity.FindProperty(nameof(LoanApplication.Revision))!;

        Assert.Equal(
            new[] { nameof(LoanApplication.CustomerId), nameof(LoanApplication.OrganizationId) },
            customerForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplication.LoanProductId), nameof(LoanApplication.OrganizationId) },
            productForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(18, amount.GetPrecision());
        Assert.Equal(4, amount.GetScale());
        Assert.Equal(typeof(string), status.GetProviderClrType());
        Assert.True(revision.IsConcurrencyToken);
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void LoanEligibilityAssessmentIsOrganizationScopedAndReferencesApplicationWithinOrganization()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanEligibilityAssessment))!;
        var applicationForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplication));
        var decision = entity.FindProperty(nameof(LoanEligibilityAssessment.Decision))!;
        var notes = entity.FindProperty(nameof(LoanEligibilityAssessment.Notes))!;

        Assert.Equal(
            new[]
            {
                nameof(LoanEligibilityAssessment.LoanApplicationId),
                nameof(LoanEligibilityAssessment.OrganizationId)
            },
            applicationForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplication.Id), nameof(LoanApplication.OrganizationId) },
            applicationForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(typeof(string), decision.GetProviderClrType());
        Assert.Equal(1000, notes.GetMaxLength());
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void LoanApplicationApprovalIsOrganizationScopedAndReferencesApplicationWithinOrganization()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanApplicationApproval))!;
        var applicationForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplication));
        var decision = entity.FindProperty(nameof(LoanApplicationApproval.Decision))!;
        var notes = entity.FindProperty(nameof(LoanApplicationApproval.Notes))!;

        Assert.Equal(
            new[]
            {
                nameof(LoanApplicationApproval.LoanApplicationId),
                nameof(LoanApplicationApproval.OrganizationId)
            },
            applicationForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplication.Id), nameof(LoanApplication.OrganizationId) },
            applicationForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(typeof(string), decision.GetProviderClrType());
        Assert.Equal(1000, notes.GetMaxLength());
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void LoanApplicationGuarantorUsesOrganizationScopedApplicationAndCustomerKeys()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanApplicationGuarantor))!;
        var applicationForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplication));
        var customerForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(Customer));

        Assert.Equal(
            new[] { nameof(LoanApplicationGuarantor.LoanApplicationId), nameof(LoanApplicationGuarantor.OrganizationId) },
            applicationForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplication.Id), nameof(LoanApplication.OrganizationId) },
            applicationForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplicationGuarantor.GuarantorCustomerId), nameof(LoanApplicationGuarantor.OrganizationId) },
            customerForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(Customer.Id), nameof(Customer.OrganizationId) },
            customerForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void LoanApplicationCollateralUsesOrganizationScopedApplicationAndOptionalCustomerKeys()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanApplicationCollateral))!;
        var applicationForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplication));
        var customerForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(Customer));

        Assert.Equal(
            new[] { nameof(LoanApplicationCollateral.LoanApplicationId), nameof(LoanApplicationCollateral.OrganizationId) },
            applicationForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplication.Id), nameof(LoanApplication.OrganizationId) },
            applicationForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplicationCollateral.OwnerCustomerId), nameof(LoanApplicationCollateral.OrganizationId) },
            customerForeignKey.Properties.Select(x => x.Name));
        Assert.True(customerForeignKey.Properties.Single(x => x.Name == nameof(LoanApplicationCollateral.OwnerCustomerId)).IsNullable);
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void LoanApplicationSanctionIsUniqueAndOrganizationScoped()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanApplicationSanction))!;
        var applicationForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplication));
        var amount = entity.FindProperty(nameof(LoanApplicationSanction.SanctionedAmount))!;

        Assert.Equal(
            new[] { nameof(LoanApplicationSanction.LoanApplicationId), nameof(LoanApplicationSanction.OrganizationId) },
            applicationForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplication.Id), nameof(LoanApplication.OrganizationId) },
            applicationForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.True(applicationForeignKey.IsUnique);
        Assert.Equal(18, amount.GetPrecision());
        Assert.Equal(4, amount.GetScale());
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void LoanApplicationDisbursementRecordIsUniqueAndOrganizationScoped()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanApplicationDisbursementRecord))!;
        var applicationForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplication));
        var amount = entity.FindProperty(nameof(LoanApplicationDisbursementRecord.Amount))!;

        Assert.Equal(
            new[] { nameof(LoanApplicationDisbursementRecord.LoanApplicationId), nameof(LoanApplicationDisbursementRecord.OrganizationId) },
            applicationForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplication.Id), nameof(LoanApplication.OrganizationId) },
            applicationForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.True(applicationForeignKey.IsUnique);
        Assert.Equal(18, amount.GetPrecision());
        Assert.Equal(4, amount.GetScale());
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void LoanAccountAndSubledgerEntriesAreOrganizationScoped()
    {
        using var db = CreateContext();
        var account = db.Model.FindEntityType(typeof(LoanAccount))!;
        var applicationForeignKey = account.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplication));
        var policyForeignKey = account.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanProductPolicyVersion));
        var accountIndex = account.GetIndexes().Single(x =>
            x.IsUnique &&
            x.Properties.Select(property => property.Name)
                .SequenceEqual(new[]
                {
                    nameof(LoanAccount.OrganizationId),
                    nameof(LoanAccount.LoanApplicationId)
                }));
        var principal = account.FindProperty(nameof(LoanAccount.PrincipalOutstanding))!;
        var entry = db.Model.FindEntityType(typeof(LoanAccountSubledgerEntry))!;
        var entryAccountForeignKey = entry.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanAccount));
        var postingForeignKey = entry.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(JournalPosting));
        var payoutRequestForeignKey = entry.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplicationDisbursementRequest));

        Assert.Equal(
            new[] { nameof(LoanAccount.LoanApplicationId), nameof(LoanAccount.OrganizationId) },
            applicationForeignKey.Properties.Select(x => x.Name));
        Assert.True(applicationForeignKey.IsUnique);
        Assert.Equal(
            new[]
            {
                nameof(LoanAccount.LoanProductPolicyVersionId),
                nameof(LoanAccount.OrganizationId),
                nameof(LoanAccount.LoanProductId)
            },
            policyForeignKey.Properties.Select(x => x.Name));
        Assert.True(policyForeignKey.Properties[0].IsNullable);
        Assert.Equal(18, principal.GetPrecision());
        Assert.Equal(4, principal.GetScale());
        Assert.NotEmpty(account.GetDeclaredQueryFilters());
        Assert.NotEmpty(entry.GetDeclaredQueryFilters());
        Assert.Contains(nameof(LoanAccountSubledgerEntry.OrganizationId),
            entryAccountForeignKey.Properties.Select(x => x.Name));
        Assert.Contains(nameof(LoanAccountSubledgerEntry.OrganizationId),
            postingForeignKey.Properties.Select(x => x.Name));
        Assert.Contains(nameof(LoanAccountSubledgerEntry.OrganizationId),
            payoutRequestForeignKey.Properties.Select(x => x.Name));
    }

    [Fact]
    public void LoanApplicationRepaymentScheduleAndInstallmentsAreOrganizationScoped()
    {
        using var db = CreateContext();
        var schedule = db.Model.FindEntityType(typeof(LoanApplicationRepaymentSchedule))!;
        var applicationForeignKey = schedule.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplication));
        var totalPrincipal = schedule.FindProperty(nameof(LoanApplicationRepaymentSchedule.TotalPrincipal))!;
        var installment = db.Model.FindEntityType(typeof(LoanApplicationRepaymentInstallment))!;
        var scheduleForeignKey = installment.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplicationRepaymentSchedule));
        var principalAmount = installment.FindProperty(nameof(LoanApplicationRepaymentInstallment.PrincipalAmount))!;

        Assert.Equal(
            new[] { nameof(LoanApplicationRepaymentSchedule.LoanApplicationId), nameof(LoanApplicationRepaymentSchedule.OrganizationId) },
            applicationForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplication.Id), nameof(LoanApplication.OrganizationId) },
            applicationForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.True(applicationForeignKey.IsUnique);
        Assert.Equal(18, totalPrincipal.GetPrecision());
        Assert.Equal(4, totalPrincipal.GetScale());
        Assert.Equal(
            new[] { nameof(LoanApplicationRepaymentInstallment.RepaymentScheduleId), nameof(LoanApplicationRepaymentInstallment.OrganizationId) },
            scheduleForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplicationRepaymentSchedule.Id), nameof(LoanApplicationRepaymentSchedule.OrganizationId) },
            scheduleForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(18, principalAmount.GetPrecision());
        Assert.Equal(4, principalAmount.GetScale());
        Assert.NotEmpty(schedule.GetDeclaredQueryFilters());
        Assert.NotEmpty(installment.GetDeclaredQueryFilters());
    }

    [Fact]
    public void LoanApplicationRepaymentEntryIsOrganizationScopedAndIdempotentPerApplication()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanApplicationRepaymentEntry))!;
        var installmentForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplicationRepaymentInstallment));
        var applicationForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplication));
        var amount = entity.FindProperty(nameof(LoanApplicationRepaymentEntry.Amount))!;
        var idempotencyIndex = entity.GetIndexes().Single(x =>
            x.IsUnique && x.Properties.Any(property =>
                property.Name == nameof(LoanApplicationRepaymentEntry.IdempotencyKey)));

        Assert.Equal(
            new[] { nameof(LoanApplicationRepaymentEntry.InstallmentId), nameof(LoanApplicationRepaymentEntry.OrganizationId) },
            installmentForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplicationRepaymentInstallment.Id), nameof(LoanApplicationRepaymentInstallment.OrganizationId) },
            installmentForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplicationRepaymentEntry.LoanApplicationId), nameof(LoanApplicationRepaymentEntry.OrganizationId) },
            applicationForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplication.Id), nameof(LoanApplication.OrganizationId) },
            applicationForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[]
            {
                nameof(LoanApplicationRepaymentEntry.OrganizationId),
                nameof(LoanApplicationRepaymentEntry.LoanApplicationId),
                nameof(LoanApplicationRepaymentEntry.IdempotencyKey)
            },
            idempotencyIndex.Properties.Select(x => x.Name));
        Assert.Equal(18, amount.GetPrecision());
        Assert.Equal(4, amount.GetScale());
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void LoanApplicationRepaymentReceiptConfirmationIsOrganizationScopedAndUniquePerEntry()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(LoanApplicationRepaymentReceiptConfirmation))!;
        var entryForeignKey = entity.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplicationRepaymentEntry));
        var uniqueRelationship = entryForeignKey.IsUnique;
        var evidenceNotes = entity.FindProperty(nameof(LoanApplicationRepaymentReceiptConfirmation.EvidenceNotes))!;

        Assert.Equal(
            new[]
            {
                nameof(LoanApplicationRepaymentReceiptConfirmation.RepaymentEntryId),
                nameof(LoanApplicationRepaymentReceiptConfirmation.OrganizationId)
            },
            entryForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[]
            {
                nameof(LoanApplicationRepaymentEntry.Id),
                nameof(LoanApplicationRepaymentEntry.OrganizationId)
            },
            entryForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.True(uniqueRelationship);
        Assert.Equal(1000, evidenceNotes.GetMaxLength());
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void LoanApplicationRestructuringRequestsAndAssessmentsAreOrganizationScopedAndUnique()
    {
        using var db = CreateContext();
        var request = db.Model.FindEntityType(typeof(LoanApplicationRestructuringRequest))!;
        var applicationForeignKey = request.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplication));
        var idempotencyIndex = request.GetIndexes().Single(x =>
            x.IsUnique && x.Properties.Any(property =>
                property.Name == nameof(LoanApplicationRestructuringRequest.IdempotencyKey)));
        var assessment = db.Model.FindEntityType(typeof(LoanApplicationRestructuringAssessment))!;
        var requestForeignKey = assessment.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(LoanApplicationRestructuringRequest));

        Assert.Equal(
            new[]
            {
                nameof(LoanApplicationRestructuringRequest.LoanApplicationId),
                nameof(LoanApplicationRestructuringRequest.OrganizationId)
            },
            applicationForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(LoanApplication.Id), nameof(LoanApplication.OrganizationId) },
            applicationForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[]
            {
                nameof(LoanApplicationRestructuringRequest.OrganizationId),
                nameof(LoanApplicationRestructuringRequest.LoanApplicationId),
                nameof(LoanApplicationRestructuringRequest.IdempotencyKey)
            },
            idempotencyIndex.Properties.Select(x => x.Name));
        Assert.Equal(
            new[]
            {
                nameof(LoanApplicationRestructuringAssessment.RestructuringRequestId),
                nameof(LoanApplicationRestructuringAssessment.OrganizationId)
            },
            requestForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(
            new[]
            {
                nameof(LoanApplicationRestructuringRequest.Id),
                nameof(LoanApplicationRestructuringRequest.OrganizationId)
            },
            requestForeignKey.PrincipalKey.Properties.Select(x => x.Name));
        Assert.True(requestForeignKey.IsUnique);
        Assert.NotEmpty(request.GetDeclaredQueryFilters());
        Assert.NotEmpty(assessment.GetDeclaredQueryFilters());
    }

    private static void AssertCompositeCustomerForeignKey<TEntity>(CredoraDbContext db)
    {
        var foreignKey = db.Model.FindEntityType(typeof(TEntity))!
            .GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(Customer));

        Assert.Contains(nameof(OrganizationScopedEntity.OrganizationId), foreignKey.Properties.Select(x => x.Name));
        Assert.Contains(nameof(OrganizationScopedEntity.OrganizationId), foreignKey.PrincipalKey.Properties.Select(x => x.Name));
    }

    private static CredoraDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseNpgsql("Host=localhost;Database=metadata_only;Username=unused;Password=unused")
            .Options;
        var context = new TestOrganizationContext();
        return new CredoraDbContext(options, context, context, new EphemeralDataProtectionProvider());
    }

    private sealed class TestOrganizationContext : IOrganizationContext, ICurrentActorContext
    {
        public Guid? OrganizationId => null;
        public bool HasOrganization => false;
        public Guid? UserId => null;
    }
}
