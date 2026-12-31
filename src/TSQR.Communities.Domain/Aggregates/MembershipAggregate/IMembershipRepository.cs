using CommunityId = TSQR.Communities.Domain.Aggregates.CommunityAggregate.CommunityId;

namespace TSQR.Communities.Domain.Aggregates.MembershipAggregate;

public interface IMembershipRepository
{
    IUnitOfWork UnitOfWork { get; }

    Task<Membership?> GetAsync(Guid userId, CommunityId communityId, CancellationToken cancellationToken = default);

    Task AddAsync(Membership membership, CancellationToken cancellationToken = default);

    void Update(Membership membership);
}
