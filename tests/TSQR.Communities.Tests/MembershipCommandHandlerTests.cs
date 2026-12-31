using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TSQR.Common.Errors;
using TSQR.Common.Events;
using TSQR.Common.Messaging;
using TSQR.Communities.Application.IntegrationEvents;
using TSQR.Communities.Application.MembershipCommands;
using TSQR.Communities.Application.MembershipEvents;
using TSQR.Communities.Domain.Aggregates.MembershipAggregate;

namespace TSQR.Communities.Tests;

public class MembershipCommandHandlerTests
{
    private static readonly Guid User = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly long Micro = TimeSpan.TicksPerMillisecond / 1000;
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeMembershipRepository _repository;
    private readonly FakeCommunityQueries _communities = new();
    private readonly FakeOutboxStore _outbox;
    private readonly FixedTimeProvider _clock = new(Now);
    private readonly IDomainEventDispatcher _dispatcher;

    public MembershipCommandHandlerTests()
    {
        _repository = new FakeMembershipRepository(_uow);
        _outbox = new FakeOutboxStore(_uow);
        var services = new ServiceCollection()
            .AddSingleton<IOutboxStore>(_outbox)
            .AddSingleton<ICrossDomainEventBus, OutboxCrossDomainEventBus>()
            .AddSingleton<IDomainEventHandler<MembershipJoined>, MembershipJoinedHandler>()
            .AddSingleton<IDomainEventHandler<MembershipLeft>, MembershipLeftHandler>()
            .AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>()
            .BuildServiceProvider();
        _dispatcher = services.GetRequiredService<IDomainEventDispatcher>();
    }

    private JoinCommunityCommandHandler JoinHandler() => new(_repository, _communities, _dispatcher, _clock);

    private LeaveCommunityCommandHandler LeaveHandler() => new(_repository, _dispatcher, _clock);

    private SwitchActiveCommunityCommandHandler SwitchHandler() => new(_repository, _communities, _dispatcher, _clock);

    private Membership Seed(int communityId, DateTime joinedAt, DateTime activatedAt, DateTime? leftAt = null)
    {
        var membership = Membership.Rehydrate(1, User, communityId, joinedAt, activatedAt, leftAt, 1);
        _repository.Items.Add(membership);
        return membership;
    }

    private static T Payload<T>(OutboxMessage message) => JsonSerializer.Deserialize<T>(message.Payload, Web)!;

    [Fact]
    public async Task Join_ActiveCommunity_AddsMembershipSavesOnceAndEnqueuesMemberJoinedCommunityWithUserIdAndCommunityId()
    {
        _communities.AddActive(5);

        var result = await JoinHandler().ExecuteAsync(new JoinCommunityCommand(User, 5));

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value.CommunityId);
        Assert.True(result.Value.IsActive);
        var added = Assert.Single(_repository.Added);
        Assert.Equal(User, added.UserId);
        Assert.Equal(1, _uow.SaveCount);
        var message = Assert.Single(_outbox.Messages);
        Assert.Equal("MemberJoinedCommunity", message.EventType);
        var payload = Payload<MemberJoinedCommunity>(message);
        Assert.Equal(User, payload.UserId);
        Assert.Equal(5, payload.CommunityId);
        Assert.Equal(0, Assert.Single(_outbox.SaveCountAtEnqueue));
    }

    [Fact]
    public async Task Join_OutboxOccurredOnEqualsMembershipActivatedAt()
    {
        _communities.AddActive(5);
        _clock.UtcNow = Now.AddTicks(7);

        await JoinHandler().ExecuteAsync(new JoinCommunityCommand(User, 5));

        var message = Assert.Single(_outbox.Messages);
        var added = Assert.Single(_repository.Added);
        Assert.Equal(added.ActivatedAt, message.OccurredOn);
        Assert.Equal(0, message.OccurredOn.Ticks % Micro);
        Assert.Equal(added.ActivatedAt, Payload<MemberJoinedCommunity>(message).OccurredOn);
    }

    [Fact]
    public async Task Join_MissingCommunity_ReturnsCommunityNotFoundAndEnqueuesNothing()
    {
        var result = await JoinHandler().ExecuteAsync(new JoinCommunityCommand(User, 99));

        Assert.True(result.IsFailure);
        Assert.Equal("CommunityNotFound", Assert.IsType<NotFoundError>(result.Error).Code);
        Assert.Empty(_outbox.Messages);
        Assert.Empty(_repository.Added);
        Assert.Equal(0, _uow.SaveCount);
    }

    [Fact]
    public async Task Join_CommunityNotActive_ReturnsCommunityNotActiveAndEnqueuesNothing()
    {
        _communities.Statuses[5] = 1;

        var result = await JoinHandler().ExecuteAsync(new JoinCommunityCommand(User, 5));

        Assert.True(result.IsFailure);
        Assert.Equal("CommunityNotActive", Assert.IsType<DomainError>(result.Error).Code);
        Assert.Empty(_outbox.Messages);
        Assert.Empty(_repository.Added);
        Assert.Equal(0, _uow.SaveCount);
    }

    [Fact]
    public async Task Join_AlreadyMember_ReturnsAlreadyMemberAndDoesNotSave()
    {
        _communities.AddActive(5);
        Seed(5, Now.AddHours(-2), Now.AddHours(-1));

        var result = await JoinHandler().ExecuteAsync(new JoinCommunityCommand(User, 5));

        Assert.True(result.IsFailure);
        Assert.Equal("AlreadyMember", Assert.IsType<ConflictError>(result.Error).Code);
        Assert.Empty(_outbox.Messages);
        Assert.Empty(_repository.Updated);
        Assert.Equal(0, _uow.SaveCount);
    }

    [Fact]
    public async Task Join_AfterLeaving_RejoinsExistingMembershipWithoutAddingARow()
    {
        _communities.AddActive(5);
        var existing = Seed(5, Now.AddHours(-3), Now.AddHours(-2), Now.AddHours(-1));

        var result = await JoinHandler().ExecuteAsync(new JoinCommunityCommand(User, 5));

        Assert.True(result.IsSuccess);
        Assert.Empty(_repository.Added);
        Assert.Same(existing, Assert.Single(_repository.Updated));
        Assert.True(existing.IsJoined);
        Assert.Equal(Now, existing.JoinedAt);
        Assert.Equal(1, _uow.SaveCount);
        var message = Assert.Single(_outbox.Messages);
        Assert.Equal("MemberJoinedCommunity", message.EventType);
        Assert.Equal(existing.ActivatedAt, message.OccurredOn);
    }

    [Fact]
    public async Task Leave_Joined_UpdatesAndEnqueuesMemberLeftCommunity()
    {
        var existing = Seed(5, Now.AddHours(-2), Now.AddHours(-1));

        var result = await LeaveHandler().ExecuteAsync(new LeaveCommunityCommand(User, 5));

        Assert.True(result.IsSuccess);
        Assert.False(existing.IsJoined);
        Assert.Same(existing, Assert.Single(_repository.Updated));
        Assert.Equal(1, _uow.SaveCount);
        var message = Assert.Single(_outbox.Messages);
        Assert.Equal("MemberLeftCommunity", message.EventType);
        var payload = Payload<MemberLeftCommunity>(message);
        Assert.Equal(User, payload.UserId);
        Assert.Equal(5, payload.CommunityId);
        Assert.Equal(existing.LeftAt, message.OccurredOn);
        Assert.Equal(0, Assert.Single(_outbox.SaveCountAtEnqueue));
    }

    [Fact]
    public async Task Leave_NoMembership_ReturnsMembershipNotFoundAndEnqueuesNothing()
    {
        var result = await LeaveHandler().ExecuteAsync(new LeaveCommunityCommand(User, 5));

        Assert.True(result.IsFailure);
        Assert.Equal("MembershipNotFound", Assert.IsType<NotFoundError>(result.Error).Code);
        Assert.Empty(_outbox.Messages);
        Assert.Equal(0, _uow.SaveCount);
    }

    [Fact]
    public async Task Switch_Joined_EnqueuesMemberJoinedCommunityWithLaterOccurredOn()
    {
        _communities.AddActive(5);
        var activatedAt = Now.AddMinutes(-5);
        var existing = Seed(5, Now.AddHours(-2), activatedAt);

        var result = await SwitchHandler().ExecuteAsync(new SwitchActiveCommunityCommand(User, 5));

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value.CommunityId);
        Assert.True(result.Value.IsActive);
        Assert.Same(existing, Assert.Single(_repository.Updated));
        Assert.Equal(1, _uow.SaveCount);
        var message = Assert.Single(_outbox.Messages);
        Assert.Equal("MemberJoinedCommunity", message.EventType);
        Assert.True(message.OccurredOn > activatedAt);
        Assert.Equal(existing.ActivatedAt, message.OccurredOn);
        Assert.Equal(Payload<MemberJoinedCommunity>(message).UserId, User);
    }

    [Fact]
    public async Task Switch_NoMembership_ReturnsMembershipNotFound()
    {
        _communities.AddActive(5);

        var result = await SwitchHandler().ExecuteAsync(new SwitchActiveCommunityCommand(User, 5));

        Assert.True(result.IsFailure);
        Assert.Equal("MembershipNotFound", Assert.IsType<NotFoundError>(result.Error).Code);
        Assert.Empty(_outbox.Messages);
        Assert.Equal(0, _uow.SaveCount);
    }

    [Fact]
    public async Task Switch_CommunityNoLongerActive_ReturnsCommunityNotActive()
    {
        _communities.Statuses[5] = 3;
        Seed(5, Now.AddHours(-2), Now.AddHours(-1));

        var result = await SwitchHandler().ExecuteAsync(new SwitchActiveCommunityCommand(User, 5));

        Assert.True(result.IsFailure);
        Assert.Equal("CommunityNotActive", Assert.IsType<DomainError>(result.Error).Code);
        Assert.Empty(_outbox.Messages);
        Assert.Equal(0, _uow.SaveCount);
    }

    [Fact]
    public async Task DomainEventsAreClearedAfterDispatch()
    {
        _communities.AddActive(5);

        await JoinHandler().ExecuteAsync(new JoinCommunityCommand(User, 5));

        Assert.Empty(Assert.Single(_repository.Added).DomainEvents);
    }
}
