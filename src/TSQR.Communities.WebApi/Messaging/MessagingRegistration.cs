using Microsoft.Extensions.DependencyInjection.Extensions;
using TSQR.Common.Events;
using TSQR.Common.Messaging;
using TSQR.Common.Messaging.RabbitMq;
using TSQR.Communities.Application.MembershipEvents;
using TSQR.Communities.Infrastructure.Dapper;

namespace TSQR.Communities.WebApi.Messaging;

public static class MessagingRegistration
{
    public static IServiceCollection AddCommunitiesMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<IOutboxStore, DapperOutboxStore>();
        services.AddScoped<ICrossDomainEventBus, OutboxCrossDomainEventBus>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddScoped<IDomainEventHandler<MembershipJoined>, MembershipJoinedHandler>();
        services.AddScoped<IDomainEventHandler<MembershipLeft>, MembershipLeftHandler>();
        services.TryAddSingleton(TimeProvider.System);

        if (!string.IsNullOrWhiteSpace(configuration["RabbitMq:Host"]))
        {
            services.AddTsqrRabbitMqTransport(configuration);
            services.Remove(services.Single(d =>
                d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(RabbitMqExchangeInitializer)));
            services.AddHostedService<ResilientRabbitMqExchangeInitializer>();
            services.AddHostedService<OutboxPublisherService>();
        }

        return services;
    }
}
