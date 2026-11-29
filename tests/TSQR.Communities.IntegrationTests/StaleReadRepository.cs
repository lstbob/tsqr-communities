using Dapper;
using Npgsql;
using TSQR.Communities.Domain;
using TSQR.Communities.Domain.Aggregates.CommunityAggregate;

namespace TSQR.Communities.IntegrationTests;

public sealed class StaleReadRepository(
    IRepository<Community, CommunityId> inner,
    string connectionString) : IRepository<Community, CommunityId>
{
    public IUnitOfWork UnitOfWork => inner.UnitOfWork;

    public async Task<Community?> GetByIdAsync(CommunityId id, CancellationToken cancellationToken = default)
    {
        var community = await inner.GetByIdAsync(id, cancellationToken);

        await using var other = new NpgsqlConnection(connectionString);
        await other.ExecuteAsync(
            "UPDATE Communities SET Description = Description WHERE Id = @Id",
            new { Id = id.Value });

        return community;
    }

    public Task AddAsync(Community entity, CancellationToken cancellationToken = default) =>
        inner.AddAsync(entity, cancellationToken);

    public void Update(Community entity) => inner.Update(entity);

    public void Delete(Community entity, string? deletedBy = null) => inner.Delete(entity, deletedBy);
}
