namespace TSQR.Communities.Domain.Aggregates.MembershipAggregate;

public sealed record MembershipLeft(Guid UserId, int CommunityId, DateTime OccurredOn) : IDomainEvent;
