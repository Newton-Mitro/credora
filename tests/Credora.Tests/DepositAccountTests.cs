using Credora.Domain.Deposits;

namespace Credora.Tests;

public sealed class DepositAccountTests
{
    [Fact]
    public void NewAccountStartsAtZeroAndRequiresApproval()
    {
        var account = new DepositAccount();

        Assert.Equal(0m, account.OpeningBalance);
        Assert.Equal(DepositAccountStatus.PendingApproval, account.Status);
        Assert.Null(account.OpeningDecision);
    }

    [Theory]
    [InlineData(DepositAccountDecision.Approved, DepositAccountStatus.Active)]
    [InlineData(DepositAccountDecision.Rejected, DepositAccountStatus.Declined)]
    public void DecisionRecordsOutcomeAndMakesRequestTerminal(
        DepositAccountDecision decision,
        DepositAccountStatus expectedStatus)
    {
        var account = NewPendingAccount();

        var record = account.RecordOpeningDecision(
            decision,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "  Reviewed supporting details.  ");

        Assert.Equal(expectedStatus, account.Status);
        Assert.Same(record, account.OpeningDecision);
        Assert.Equal("Reviewed supporting details.", record.Notes);
        Assert.Equal(1, account.Revision);
        Assert.Throws<InvalidOperationException>(() => account.RecordOpeningDecision(
            decision,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Second decision"));
    }

    [Fact]
    public void AccountOpenerCannotDecideOpeningRequest()
    {
        var account = NewPendingAccount();

        var exception = Assert.Throws<InvalidOperationException>(() => account.RecordOpeningDecision(
            DepositAccountDecision.Approved,
            account.CreatedById!.Value,
            DateTimeOffset.UtcNow,
            "Self approval"));

        Assert.Contains("cannot decide", exception.Message);
        Assert.Equal(DepositAccountStatus.PendingApproval, account.Status);
        Assert.Null(account.OpeningDecision);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void DecisionRequiresNotes(string notes)
    {
        var account = NewPendingAccount();

        Assert.Throws<InvalidOperationException>(() => account.RecordOpeningDecision(
            DepositAccountDecision.Approved,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            notes));
    }

    [Fact]
    public void DecisionRejectsNotesOverMaximumLength()
    {
        var account = NewPendingAccount();

        Assert.Throws<InvalidOperationException>(() => account.RecordOpeningDecision(
            DepositAccountDecision.Approved,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            new string('x', 1001)));
    }

    private static DepositAccount NewPendingAccount() => new()
    {
        OrganizationId = Guid.NewGuid(),
        CustomerId = Guid.NewGuid(),
        DepositProductId = Guid.NewGuid(),
        DepositProductPolicyVersionId = Guid.NewGuid(),
        AccountReference = "DA-TEST",
        CurrencyCode = "BDT",
        CreatedById = Guid.NewGuid()
    };
}
