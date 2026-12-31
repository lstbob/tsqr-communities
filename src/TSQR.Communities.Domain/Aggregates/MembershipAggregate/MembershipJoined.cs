namespace TSQR.Communities.Domain.Aggregates.MembershipAggregate;

public sealed record MembershipJoined(Guid UserId, int CommunityId, DateTime OccurredOn) : IDomainEvent;
