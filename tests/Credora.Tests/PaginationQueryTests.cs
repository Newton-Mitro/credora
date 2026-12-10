using Credora.Api.Contracts;

namespace Credora.Tests;

public sealed class PaginationQueryTests
{
    [Fact]
    public void DefaultsToFirstPageAndStandardPageSize()
    {
        var query = new PaginationQuery();

        Assert.True(query.IsValid);
        Assert.Equal(1, query.Page);
        Assert.Equal(PaginationQuery.DefaultPageSize, query.PageSize);
        Assert.Equal(0, query.Offset);
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public void RejectsInvalidOrOverflowingOffsets(int page, int pageSize)
    {
        var query = new PaginationQuery { Page = page, PageSize = pageSize };

        Assert.False(query.IsValid);
    }

    [Fact]
    public void CalculatesOffsetForRequestedPage()
    {
        var query = new PaginationQuery { Page = 3, PageSize = 10 };

        Assert.True(query.IsValid);
        Assert.Equal(20, query.Offset);
    }
}
