using Credora.Domain.Shares;

namespace Credora.Tests;

public sealed class SharePurchaseTransactionTests
{
    [Fact]
    public void ApproveRequiresAnotherStaffMemberAndPostsOnce()
    {
        var maker = Guid.NewGuid();
        var checker = Guid.NewGuid();
        var posting = Guid.NewGuid();
        var transaction = CreatePendingPurchase(maker);

        Assert.Throws<InvalidOperationException>(() =>
            transaction.Approve(maker, DateTimeOffset.UtcNow, posting));

        var resolvedAt = DateTimeOffset.UtcNow;
        transaction.Approve(checker, resolvedAt, posting);

        Assert.Equal(SharePurchaseStatus.Posted, transaction.Status);
        Assert.Equal(checker, transaction.ResolvedById);
        Assert.Equal(resolvedAt, transaction.ResolvedAt);
        Assert.Equal(posting, transaction.JournalPostingId);
        Assert.Throws<InvalidOperationException>(() =>
            transaction.Approve(Guid.NewGuid(), DateTimeOffset.UtcNow, Guid.NewGuid()));
    }

    [Fact]
    public void RejectRequiresAnotherStaffMemberAndAReason()
    {
        var maker = Guid.NewGuid();
        var checker = Guid.NewGuid();
        var transaction = CreatePendingPurchase(maker);

        Assert.Throws<InvalidOperationException>(() =>
            transaction.Reject(maker, DateTimeOffset.UtcNow, "Not allowed"));
        Assert.Throws<InvalidOperationException>(() =>
            transaction.Reject(checker, DateTimeOffset.UtcNow, " "));

        transaction.Reject(checker, DateTimeOffset.UtcNow, "  Incorrect member  ");

        Assert.Equal(SharePurchaseStatus.Rejected, transaction.Status);
        Assert.Equal(checker, transaction.ResolvedById);
        Assert.Equal("Incorrect member", transaction.RejectionReason);
        Assert.Null(transaction.JournalPostingId);
    }

    private static SharePurchaseTransaction CreatePendingPurchase(Guid recordedById) => new()
    {
        RecordedById = recordedById,
        Status = SharePurchaseStatus.PendingApproval
    };
}
