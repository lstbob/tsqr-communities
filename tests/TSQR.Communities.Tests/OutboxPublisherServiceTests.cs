using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TSQR.Common.Messaging;
using TSQR.Communities.Domain;
using TSQR.Communities.WebApi.Messaging;

namespace TSQR.Communities.Tests;

public class OutboxPublisherServiceTests
{
    private static OutboxMessage NewMessage(string type) =>
        new(Guid.NewGuid(), type, "{}", DateTime.UtcNow, 0, null);

    [Fact]
    public async Task PublishesPendingMessagesAndMarksThemProcessed()
    {
        var first = NewMessage("MemberJoinedCommunity");
        var second = NewMessage("MemberLeftCommunity");
        var store = new FakeOutboxStore();
        store.Seed(first, second);
        var transport = new RecordingTransport();

        await RunAsync(store, transport, () => store.ProcessedCount == 2);

        Assert.Equal(["MemberJoinedCommunity", "MemberLeftCommunity"], transport.Published.Select(m => m.EventType).ToArray());
        Assert.Contains(first.EventId, store.Processed);
        Assert.Contains(second.EventId, store.Processed);
        Assert.Empty(store.Failures);
    }

    [Fact]
    public async Task TransportFailure_MarksMessageFailedAndContinuesWithNext()
    {
        var first = NewMessage("MemberJoinedCommunity");
        var second = NewMessage("MemberLeftCommunity");
        var store = new FakeOutboxStore();
        store.Seed(first, second);
        var transport = new RecordingTransport();
        transport.FailFor.Add(first.EventId);

        await RunAsync(store, transport, () => store.ProcessedCount == 1 && store.FailureCount == 1);

        Assert.Contains("broker down", store.Failures[first.EventId]);
        Assert.DoesNotContain(first.EventId, store.Processed);
        Assert.Contains(second.EventId, store.Processed);
        Assert.Equal(second.EventId, Assert.Single(transport.Published).EventId);
    }

    private static async Task RunAsync(FakeOutboxStore store, RecordingTransport transport, Func<bool> done)
    {
        await using var provider = new ServiceCollection()
            .AddScoped<IOutboxStore>(_ => store)
            .AddScoped<IIntegrationEventTransport>(_ => transport)
            .AddScoped<IUnitOfWork, FakeUnitOfWork>()
            .BuildServiceProvider();
        var service = new OutboxPublisherService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<OutboxPublisherService>.Instance);

        await service.StartAsync(CancellationToken.None);
        try
        {
            var deadline = DateTime.UtcNow.AddSeconds(20);
            while (!done() && DateTime.UtcNow < deadline)
                await Task.Delay(50);

            Assert.True(done(), "The outbox publisher did not reach the expected state in time.");
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }
}
