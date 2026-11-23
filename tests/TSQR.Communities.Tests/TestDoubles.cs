using TSQR.Common.Results;
using TSQR.Communities.Application.Queries;
using TSQR.Communities.Domain;

namespace TSQR.Communities.Tests;

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}

internal sealed class FakeRepository<TAggregateRoot, TId>(FakeUnitOfWork uow)
    : IRepository<TAggregateRoot, TId>
    where TAggregateRoot : Entity<TId>, IAggregateRoot
    where TId : ValueObject
{
    private int _nextId = 1;

    public List<TAggregateRoot> Items { get; } = [];

    public IUnitOfWork UnitOfWork { get; } = uow;

    public Task<TAggregateRoot?> GetByIdAsync(
        TId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(entity => entity.Id.Equals(id)));

    public Task AddAsync(
        TAggregateRoot entity, CancellationToken cancellationToken = default)
    {
        if (entity.IsTransient())
        {
            var id = (TId)Activator.CreateInstance(typeof(TId), _nextId++)!;
            entity.SetAssignedId(id);
        }

        Items.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(TAggregateRoot entity) { }

    public void Delete(TAggregateRoot entity, string? deletedBy = null) => Items.Remove(entity);
}

internal sealed class FakeCommunitySlugQueries : ICommunitySlugQueries
{
    public HashSet<string> ExistingSlugs { get; } = new(StringComparer.Ordinal);
    public int Calls { get; private set; }

    public Task<bool> SlugExistsAsync(string slug, CancellationToken ct = default)
    {
        Calls++;
        return Task.FromResult(ExistingSlugs.Contains(slug));
    }
}
