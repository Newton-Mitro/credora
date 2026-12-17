using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.Loans;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class LoanAccountActivationTests
{
    [Fact]
    public async Task RecordingSanctionPersistsApprovedTermAndEffectivePolicy()
    {
        var organizationId = Guid.NewGuid();
        var sanctionerId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId, sanctionerId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var application = new LoanApplication
        {
            OrganizationId = organizationId,
            CustomerId = Guid.NewGuid(),
            LoanProductId = Guid.NewGuid(),
            ApplicationNumber = "APP-2027-002",
            RequestedAmount = 200m,
            CurrencyCode = "BDT",
            CreatedById = Guid.NewGuid()
        };
        var policy = LoanProductPolicyVersion.FromProduct(
            new LoanProduct
            {
                Id = application.LoanProductId,
                OrganizationId = organizationId,
                AnnualRatePercent = 12m,
                InterestCalculationMethod = LoanInterestCalculationMethod.ReducingBalance,
                MinimumTermMonths = 6,
                MaximumTermMonths = 60,
                RepaymentFrequency = LoanRepaymentFrequency.Monthly,
                GracePeriodDays = 7,
                ProcessingFeePercent = 0m,
                LateFeePercent = 0m,
                RequiresGuarantor = false,
                RequiresCollateral = false
            },
            DateTimeOffset.UtcNow);
        application.AttachPolicyVersion(policy.Id);
        application.LoanProductPolicyVersion = policy;
        application.Submit(Guid.NewGuid(), DateTimeOffset.UtcNow);
        application.Status = LoanApplicationStatus.Approved;
        application.Approvals.Add(new LoanApplicationApproval
        {
            OrganizationId = organizationId,
            LoanApplicationId = application.Id,
            Decision = LoanApprovalDecision.Approved,
            ApproverUserId = Guid.NewGuid(),
            DecidedAt = DateTimeOffset.UtcNow,
            Notes = "Approved."
        });

        await using var db = CreateDbContext(options, context);
        db.LoanProductPolicyVersions.Add(policy);
        db.LoanApplications.Add(application);
        await db.SaveChangesAsync();

        var controller = new LoanApplicationsController(db, context, context);
        var result = await controller.RecordSanction(
            application.Id,
            new LoanApplicationSanctionRequest(150m, 24, "Approved term."),
            CancellationToken.None);
        Assert.True(result.Result is OkObjectResult, (result.Result as ObjectResult)?.Value?.ToString());
        var response = Assert.IsType<LoanApplicationResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);

        Assert.Equal(24, response.Sanction!.TermMonths);
        Assert.Equal(policy.Id, response.LoanProductPolicyVersionId);
        Assert.Equal(policy.Id, response.EffectivePolicy!.Id);
    }

    [Fact]
    public async Task ApprovingPostedPayoutCreatesAccountAndOpeningSubledgerEntryOnce()
    {
        var organizationId = Guid.NewGuid();
        var checkerId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId, checkerId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var receivableAccountId = Guid.NewGuid();
        var fundingAccountId = Guid.NewGuid();
        var interestIncomeAccountId = Guid.NewGuid();
        var feeIncomeAccountId = Guid.NewGuid();
        var application = CreatePendingPayoutApplication(
            organizationId,
            receivableAccountId,
            fundingAccountId);
        var requestId = application.DisbursementRequests.Single().Id;

        await using (var seedDb = CreateDbContext(options, context))
        {
            seedDb.LoanApplications.Add(application);
            seedDb.ChartOfAccounts.AddRange(
                CreateAssetAccount(organizationId, receivableAccountId, "1200", "Loans receivable"),
                CreateAssetAccount(organizationId, fundingAccountId, "1000", "Bank account"),
                CreateIncomeAccount(organizationId, interestIncomeAccountId, "4100", "Interest income"),
                CreateIncomeAccount(organizationId, feeIncomeAccountId, "4200", "Processing fee income"));
            seedDb.LoanProducts.Add(new LoanProduct
            {
                Id = application.LoanProductId,
                OrganizationId = organizationId,
                Code = "GL-TEST",
                Name = "General loan",
                CurrencyCode = "BDT",
                LoanReceivableAccountId = receivableAccountId,
                InterestIncomeAccountId = interestIncomeAccountId,
                ProcessingFeeIncomeAccountId = feeIncomeAccountId,
                AnnualRatePercent = 12m,
                InterestCalculationMethod = LoanInterestCalculationMethod.ReducingBalance,
                MinimumTermMonths = 6,
                MaximumTermMonths = 60,
                RepaymentFrequency = LoanRepaymentFrequency.Monthly,
                GracePeriodDays = 7,
                ProcessingFeePercent = 0m,
                LateFeePercent = 0m,
                RequiresGuarantor = false,
                RequiresCollateral = false
            });
            seedDb.AccountingPeriods.Add(new AccountingPeriod
            {
                OrganizationId = organizationId,
                Code = "2027-01",
                Name = "January 2027",
                StartDate = new DateOnly(2027, 1, 1),
                EndDate = new DateOnly(2027, 1, 31)
            });
            await seedDb.SaveChangesAsync();
        }

        await using var db = CreateDbContext(options, context);
        var controller = new LoanApplicationsController(db, context, context);
        var approved = await controller.ApproveDisbursementRequest(
            application.Id,
            requestId,
            CancellationToken.None);
        var response = Assert.IsType<LoanApplicationResponse>(
            Assert.IsType<OkObjectResult>(approved.Result).Value);

        var account = Assert.IsType<LoanAccountResponse>(response.LoanAccount);
        Assert.Equal("BDT", account.CurrencyCode);
        Assert.Equal(150m, account.DisbursedPrincipal);
        Assert.Equal(150m, account.PrincipalOutstanding);
        Assert.Equal(0m, account.AccruedInterest);
        Assert.Equal(0m, account.OutstandingCharges);
        Assert.Equal(150m, account.TotalOutstanding);
        Assert.Equal(LoanAccountStatus.Active, account.Status);
        Assert.Equal(receivableAccountId, account.LoanReceivableAccountId);
        Assert.Equal(interestIncomeAccountId, account.InterestIncomeAccountId);
        Assert.Equal(feeIncomeAccountId, account.ProcessingFeeIncomeAccountId);
        var entry = Assert.Single(account.SubledgerEntries);
        Assert.Equal(LoanAccountSubledgerEntryType.Disbursement, entry.Type);
        Assert.Equal(response.DisbursementRecord!.JournalPostingId, entry.JournalPostingId);
        Assert.NotNull(response.RepaymentSchedule);
        Assert.True(response.RepaymentSchedule!.PolicyGenerated);
        Assert.Equal(24, response.RepaymentSchedule.TermMonths);
        Assert.Equal(24, response.RepaymentSchedule.Installments.Count);

        var retry = await controller.ApproveDisbursementRequest(
            application.Id,
            requestId,
            CancellationToken.None);
        var retriedResponse = Assert.IsType<LoanApplicationResponse>(
            Assert.IsType<OkObjectResult>(retry.Result).Value);
        Assert.Equal(account.Id, retriedResponse.LoanAccount!.Id);
        Assert.Equal(1, await db.LoanAccounts.CountAsync());
        Assert.Equal(1, await db.LoanAccountSubledgerEntries.CountAsync());
        Assert.Equal(1, await db.JournalPostings.CountAsync());
    }

    private static LoanApplication CreatePendingPayoutApplication(
        Guid organizationId,
        Guid receivableAccountId,
        Guid fundingAccountId)
    {
        var application = new LoanApplication
        {
            OrganizationId = organizationId,
            CustomerId = Guid.NewGuid(),
            LoanProductId = Guid.NewGuid(),
            ApplicationNumber = "APP-2027-001",
            RequestedAmount = 200m,
            CurrencyCode = "BDT",
            CreatedById = Guid.NewGuid()
        };
        var product = new LoanProduct
        {
            Id = application.LoanProductId,
            OrganizationId = organizationId,
            AnnualRatePercent = 12m,
            InterestCalculationMethod = LoanInterestCalculationMethod.ReducingBalance,
            MinimumTermMonths = 6,
            MaximumTermMonths = 60,
            RepaymentFrequency = LoanRepaymentFrequency.Monthly,
            GracePeriodDays = 7,
            ProcessingFeePercent = 0m,
            LateFeePercent = 0m,
            RequiresGuarantor = false,
            RequiresCollateral = false
        };
        var policy = LoanProductPolicyVersion.FromProduct(product, DateTimeOffset.UtcNow);
        application.AttachPolicyVersion(policy.Id);
        application.LoanProductPolicyVersion = policy;
        application.Status = LoanApplicationStatus.Approved;
        application.Approvals.Add(new LoanApplicationApproval
        {
            OrganizationId = organizationId,
            LoanApplicationId = application.Id,
            Decision = LoanApprovalDecision.Approved,
            ApproverUserId = Guid.NewGuid(),
            DecidedAt = DateTimeOffset.UtcNow,
            Notes = "Approved."
        });
        application.RecordSanction(
            150m, 24, policy, Guid.NewGuid(), DateTimeOffset.UtcNow, "Sanctioned.");
        application.RequestDisbursement(
            Guid.NewGuid(),
            150m,
            LoanDisbursementChannel.BankTransfer,
            receivableAccountId,
            fundingAccountId,
            null,
            "BANK-2027-001",
            new DateOnly(2027, 1, 15),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Transfer sent.");
        return application;
    }

    private static ChartOfAccount CreateAssetAccount(
        Guid organizationId,
        Guid id,
        string code,
        string name) =>
        new()
        {
            Id = id,
            OrganizationId = organizationId,
            Code = code,
            Name = name,
            AccountType = ChartAccountType.Asset,
            NormalBalance = NormalBalance.Debit,
            AllowDirectPosting = true,
            IsActive = true
        };

    private static ChartOfAccount CreateIncomeAccount(
        Guid organizationId,
        Guid id,
        string code,
        string name) =>
        new()
        {
            Id = id,
            OrganizationId = organizationId,
            Code = code,
            Name = name,
            AccountType = ChartAccountType.Income,
            NormalBalance = NormalBalance.Credit,
            AllowDirectPosting = true,
            IsActive = true
        };

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private sealed class TestOrganizationContext(Guid organizationId, Guid userId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => userId;
    }
}
