using TSQR.Common.Messaging;
using TSQR.Communities.Application.IntegrationEvents;

namespace TSQR.Communities.Application.MembershipEvents;

public sealed class MembershipJoinedHandler(ICrossDomainEventBus bus) : IDomainEventHandler<MembershipJoined>
{
    public async ValueTask HandleAsync(MembershipJoined domainEvent, CancellationToken cancellationToken = default)
    {
        await bus.PublishAsync(
            new MemberJoinedCommunity
            {
                UserId = domainEvent.UserId,
                CommunityId = domainEvent.CommunityId,
                OccurredOn = domainEvent.OccurredOn,
            },
            cancellationToken);
    }
}
