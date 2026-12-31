using TSQR.Common.Messaging;
using TSQR.Communities.Application.Queries;
using TSQR.Communities.Domain;
using TSQR.Communities.Domain.Aggregates.MembershipAggregate;

namespace TSQR.Communities.Tests;

internal sealed class FakeMembershipRepository(FakeUnitOfWork uow) : IMembershipRepository
{
    private int _nextId = 1;

    public List<Membership> Items { get; } = [];

    public List<Membership> Added { get; } = [];

    public List<Membership> Updated { get; } = [];

    public IUnitOfWork UnitOfWork { get; } = uow;

    public Task<Membership?> GetAsync(Guid userId, CommunityId communityId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(m => m.UserId == userId && m.CommunityId.Value == communityId.Value));

    public Task AddAsync(Membership membership, CancellationToken cancellationToken = default)
    {
        if (membership.IsTransient())
            membership.SetAssignedId(new MembershipId(_nextId++));

        Items.Add(membership);
        Added.Add(membership);
        return Task.CompletedTask;
    }

    public void Update(Membership membership) => Updated.Add(membership);
}

internal sealed class FakeCommunityQueries : ICommunityQueries
{
    public Dictionary<int, int> Statuses { get; } = [];

    public void AddActive(int id) => Statuses[id] = 2;

    public Task<CommunityDetail?> GetCommunityByIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult<CommunityDetail?>(
            Statuses.TryGetValue(id, out var status)
                ? new CommunityDetail(
                    id, 1, $"Community {id}", $"community-{id}", "Description", null, null,
                    status, status == 2 ? "Active" : "PendingConfirmation", DateTime.UtcNow, "Alfama", "Lisbon", "Portugal")
                : null);

    public Task<PagedResult<CountryListItem>> GetCountriesAsync(int page, int pageSize, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<PagedResult<CityListItem>> GetCitiesAsync(int? countryId, int page, int pageSize, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<PagedResult<NeighbourhoodListItem>> GetNeighbourhoodsAsync(int? cityId, int page, int pageSize, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<PagedResult<CommunityListItem>> GetCommunitiesAsync(
        string? country, string? city, int? status, int page, int pageSize, CancellationToken ct = default) =>
        throw new NotSupportedException();
}

internal sealed class FakeOutboxStore(FakeUnitOfWork? uow = null) : IOutboxStore
{
    private readonly object _gate = new();
    private readonly List<OutboxMessage> _pending = [];

    public List<OutboxMessage> Messages { get; } = [];

    public List<int> SaveCountAtEnqueue { get; } = [];

    public Dictionary<Guid, string> Failures { get; } = [];

    public HashSet<Guid> Processed { get; } = [];

    public Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            Messages.Add(message);
            SaveCountAtEnqueue.Add(uow?.SaveCount ?? 0);
        }

        return Task.CompletedTask;
    }

    public void Seed(params OutboxMessage[] messages)
    {
        lock (_gate)
            _pending.AddRange(messages);
    }

    public Task<IReadOnlyCollection<OutboxMessage>> DequeueAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            IReadOnlyCollection<OutboxMessage> result = _pending
                .Where(m => !Processed.Contains(m.EventId) && !Failures.ContainsKey(m.EventId))
                .Take(batchSize)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task MarkProcessedAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        lock (_gate)
            Processed.Add(eventId);
        return Task.CompletedTask;
    }

    public Task MarkFailedAsync(Guid eventId, string error, CancellationToken cancellationToken = default)
    {
        lock (_gate)
            Failures[eventId] = error;
        return Task.CompletedTask;
    }

    public int ProcessedCount
    {
        get { lock (_gate) return Processed.Count; }
    }

    public int FailureCount
    {
        get { lock (_gate) return Failures.Count; }
    }
}

internal sealed class RecordingTransport : IIntegrationEventTransport
{
    private readonly object _gate = new();

    public List<OutboxMessage> Published { get; } = [];

    public HashSet<Guid> FailFor { get; } = [];

    public int PublishedCount
    {
        get { lock (_gate) return Published.Count; }
    }

    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (FailFor.Contains(message.EventId))
                throw new InvalidOperationException("broker down");

            Published.Add(message);
        }

        return Task.CompletedTask;
    }
}

internal sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
{
    public DateTime UtcNow { get; set; } = utcNow;

    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(UtcNow, DateTimeKind.Utc));
}
