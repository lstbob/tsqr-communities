using TSQR.Communities.WebApi.Controllers;

namespace TSQR.Communities.Tests;

public class PaginationTests
{
    [Theory]
    [InlineData(0, 0, 1, 50)]
    [InlineData(-3, -1, 1, 50)]
    [InlineData(1, 1, 1, 1)]
    [InlineData(2, 200, 2, 200)]
    [InlineData(3, 201, 3, 200)]
    public void Normalize_ClampsPageAndPageSize(
        int page,
        int pageSize,
        int expectedPage,
        int expectedPageSize)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);

        Assert.Equal(expectedPage, normalizedPage);
        Assert.Equal(expectedPageSize, normalizedPageSize);
    }
}
