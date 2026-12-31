using TSQR.Common.Messaging;
using TSQR.Communities.Application.IntegrationEvents;

namespace TSQR.Communities.Application.MembershipEvents;

public sealed class MembershipLeftHandler(ICrossDomainEventBus bus) : IDomainEventHandler<MembershipLeft>
{
    public async ValueTask HandleAsync(MembershipLeft domainEvent, CancellationToken cancellationToken = default)
    {
        await bus.PublishAsync(
            new MemberLeftCommunity
            {
                UserId = domainEvent.UserId,
                CommunityId = domainEvent.CommunityId,
                OccurredOn = domainEvent.OccurredOn,
            },
            cancellationToken);
    }
}
