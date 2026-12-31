using TSQR.Common.Messaging;

namespace TSQR.Communities.Application.IntegrationEvents;

[IntegrationEventName("MemberJoinedCommunity")]
public sealed record MemberJoinedCommunity : IntegrationEvent
{
    public Guid UserId { get; init; }
}
