using TSQR.Common.Messaging;

namespace TSQR.Communities.Application.IntegrationEvents;

[IntegrationEventName("MemberLeftCommunity")]
public sealed record MemberLeftCommunity : IntegrationEvent
{
    public Guid UserId { get; init; }
}
