using TSQR.Communities.Infrastructure.Dapper;
using TSQR.Communities.Infrastructure.Dapper.Mappings;

namespace TSQR.Communities.Tests;

public sealed class SqlEntityMappingHardeningTests
{
    private static readonly ISqlEntityMapping[] Mappings =
    [
        new CountryMapping(),
        new CityMapping(),
        new NeighbourhoodMapping(),
        new CommunityMapping(),
    ];

    [Fact]
    public void EveryGetByIdStatementUsesExplicitColumnsAndFiltersSoftDeletedRows()
    {
        foreach (var mapping in Mappings)
        {
            Assert.DoesNotContain("SELECT *", mapping.GetByIdSql, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("DeletedAt IS NULL", mapping.GetByIdSql);
        }
    }

    [Fact]
    public void EveryUpdateStatementChecksAndReturnsRowVersion()
    {
        foreach (var mapping in Mappings)
        {
            Assert.Contains("xmin::text::bigint = @RowVersion", mapping.UpdateSql);
            Assert.EndsWith("RETURNING xmin::text::bigint", mapping.UpdateSql.TrimEnd());
            Assert.Contains("DeletedAt IS NULL", mapping.UpdateSql);
        }
    }

    [Fact]
    public void EveryDeleteStatementIsASoftDeleteAndChecksRowVersion()
    {
        foreach (var mapping in Mappings)
        {
            Assert.DoesNotContain("DELETE FROM", mapping.DeleteSql, StringComparison.OrdinalIgnoreCase);
            Assert.StartsWith("UPDATE ", mapping.DeleteSql, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("DeletedAt = NOW()", mapping.DeleteSql);
            Assert.Contains("DeletedBy = @DeletedBy", mapping.DeleteSql);
            Assert.Contains("xmin::text::bigint = @RowVersion", mapping.DeleteSql);
        }
    }

    [Fact]
    public void CommunityUpdateDoesNotRewriteTheSlug()
    {
        var mapping = new CommunityMapping();

        Assert.DoesNotContain("Slug", mapping.UpdateSql, StringComparison.OrdinalIgnoreCase);
    }
}
