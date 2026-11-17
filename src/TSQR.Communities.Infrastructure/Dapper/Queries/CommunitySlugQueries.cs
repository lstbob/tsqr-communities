namespace TSQR.Communities.Infrastructure.Dapper.Queries;

public sealed class CommunitySlugQueries(ISqlUnitOfWork uow) : ICommunitySlugQueries
{
    public async Task<bool> SlugExistsAsync(string slug, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        const string sql = @"SELECT EXISTS (
            SELECT 1 FROM Communities
            WHERE Slug = @slug AND DeletedAt IS NULL)";

        return await uow.Connection.ExecuteScalarAsync<bool>(sql, new { slug });
    }
}
