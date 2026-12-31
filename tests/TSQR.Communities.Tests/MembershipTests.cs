using TSQR.Common.Errors;
using TSQR.Communities.Domain.Aggregates.MembershipAggregate;

namespace TSQR.Communities.Tests;

public class MembershipTests
{
    private static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTime T = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly long Micro = TimeSpan.TicksPerMillisecond / 1000;

    private static Membership Joined(DateTime at) =>
        Membership.Create(User, new CommunityId(5), at).Value;

    [Fact]
    public void Create_WithValidInput_IsJoinedWithJoinedAtEqualToActivatedAtAndRaisesMembershipJoined()
    {
        var result = Membership.Create(User, new CommunityId(5), T);

        Assert.True(result.IsSuccess);
        var membership = result.Value;
        Assert.Equal(User, membership.UserId);
        Assert.Equal(5, membership.CommunityId.Value);
        Assert.True(membership.IsJoined);
        Assert.Null(membership.LeftAt);
        Assert.Equal(membership.JoinedAt, membership.ActivatedAt);
        var raised = Assert.IsType<MembershipJoined>(Assert.Single(membership.DomainEvents));
        Assert.Equal(User, raised.UserId);
        Assert.Equal(5, raised.CommunityId);
        Assert.Equal(membership.ActivatedAt, raised.OccurredOn);
    }

    [Fact]
    public void Create_WithEmptyUserId_ReturnsValidationError()
    {
        var result = Membership.Create(Guid.Empty, new CommunityId(5), T);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Create_WithNonPositiveCommunityId_ReturnsValidationError(int communityId)
    {
        var result = Membership.Create(User, new CommunityId(communityId), T);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
    }

    [Theory]
    [InlineData(DateTimeKind.Unspecified)]
    [InlineData(DateTimeKind.Local)]
    public void Create_WithNonUtcTime_ReturnsValidationError(DateTimeKind kind)
    {
        var result = Membership.Create(User, new CommunityId(5), new DateTime(T.Ticks, kind));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
    }

    [Fact]
    public void Create_TruncatesEventTimeToWholeMicroseconds()
    {
        var membership = Membership.Create(User, new CommunityId(5), T.AddTicks(7)).Value;

        var raised = Assert.IsType<MembershipJoined>(Assert.Single(membership.DomainEvents));
        Assert.Equal(0, raised.OccurredOn.Ticks % Micro);
        Assert.Equal(0, membership.JoinedAt.Ticks % Micro);
        Assert.Equal(0, membership.ActivatedAt.Ticks % Micro);
        Assert.Equal(T, raised.OccurredOn);
    }

    [Fact]
    public void Leave_WhenJoined_SetsLeftAtAndRaisesMembershipLeft()
    {
        var membership = Joined(T);
        membership.ClearDomainEvents();

        var result = membership.Leave(T.AddHours(1));

        Assert.True(result.IsSuccess);
        Assert.False(membership.IsJoined);
        Assert.Equal(T.AddHours(1), membership.LeftAt);
        var raised = Assert.IsType<MembershipLeft>(Assert.Single(membership.DomainEvents));
        Assert.Equal(User, raised.UserId);
        Assert.Equal(5, raised.CommunityId);
        Assert.Equal(T.AddHours(1), raised.OccurredOn);
    }

    [Fact]
    public void Leave_WhenAlreadyLeft_ReturnsMembershipNotFoundAndRaisesNothing()
    {
        var membership = Joined(T);
        membership.Leave(T.AddHours(1));
        membership.ClearDomainEvents();

        var result = membership.Leave(T.AddHours(2));

        Assert.True(result.IsFailure);
        Assert.Equal("MembershipNotFound", Assert.IsType<NotFoundError>(result.Error).Code);
        Assert.Empty(membership.DomainEvents);
        Assert.Equal(T.AddHours(1), membership.LeftAt);
    }

    [Fact]
    public void Rejoin_WhenLeft_ClearsLeftAtResetsJoinedAtAndRaisesMembershipJoined()
    {
        var membership = Joined(T);
        membership.Leave(T.AddHours(1));
        membership.ClearDomainEvents();

        var result = membership.Rejoin(T.AddHours(2));

        Assert.True(result.IsSuccess);
        Assert.True(membership.IsJoined);
        Assert.Null(membership.LeftAt);
        Assert.Equal(T.AddHours(2), membership.JoinedAt);
        Assert.Equal(T.AddHours(2), membership.ActivatedAt);
        var raised = Assert.IsType<MembershipJoined>(Assert.Single(membership.DomainEvents));
        Assert.Equal(T.AddHours(2), raised.OccurredOn);
    }

    [Fact]
    public void Rejoin_WhenJoined_ReturnsAlreadyMemberConflict()
    {
        var membership = Joined(T);
        membership.ClearDomainEvents();

        var result = membership.Rejoin(T.AddHours(1));

        Assert.True(result.IsFailure);
        Assert.Equal("AlreadyMember", Assert.IsType<ConflictError>(result.Error).Code);
        Assert.Empty(membership.DomainEvents);
        Assert.Equal(T, membership.ActivatedAt);
    }

    [Fact]
    public void Activate_WhenJoined_MovesActivatedAtKeepsJoinedAtAndRaisesMembershipJoined()
    {
        var membership = Joined(T);
        membership.ClearDomainEvents();

        var result = membership.Activate(T.AddHours(1));

        Assert.True(result.IsSuccess);
        Assert.Equal(T, membership.JoinedAt);
        Assert.Equal(T.AddHours(1), membership.ActivatedAt);
        var raised = Assert.IsType<MembershipJoined>(Assert.Single(membership.DomainEvents));
        Assert.Equal(T.AddHours(1), raised.OccurredOn);
    }

    [Fact]
    public void Activate_WhenLeft_ReturnsMembershipNotFound()
    {
        var membership = Joined(T);
        membership.Leave(T.AddHours(1));
        membership.ClearDomainEvents();

        var result = membership.Activate(T.AddHours(2));

        Assert.True(result.IsFailure);
        Assert.Equal("MembershipNotFound", Assert.IsType<NotFoundError>(result.Error).Code);
        Assert.Empty(membership.DomainEvents);
    }

    [Fact]
    public void Activate_WithClockNotAdvanced_EventTimeIsOneMicrosecondAfterLatest()
    {
        var membership = Joined(T);
        membership.ClearDomainEvents();

        membership.Activate(T);

        var raised = Assert.IsType<MembershipJoined>(Assert.Single(membership.DomainEvents));
        Assert.Equal(T.AddTicks(Micro), raised.OccurredOn);
        Assert.Equal(T.AddTicks(Micro), membership.ActivatedAt);
        Assert.Equal(T, membership.JoinedAt);
    }

    [Fact]
    public void Leave_WithClockBehindActivatedAt_EventTimeIsStrictlyLater()
    {
        var membership = Joined(T);
        membership.Activate(T.AddMinutes(5));
        membership.ClearDomainEvents();

        membership.Leave(T.AddHours(-1));

        var raised = Assert.IsType<MembershipLeft>(Assert.Single(membership.DomainEvents));
        Assert.Equal(T.AddMinutes(5).AddTicks(Micro), raised.OccurredOn);
        Assert.Equal(raised.OccurredOn, membership.LeftAt);
        Assert.True(raised.OccurredOn > membership.JoinedAt);
        Assert.True(raised.OccurredOn > membership.ActivatedAt);
    }

    [Fact]
    public void Rehydrate_RestoresStateWithoutValidationOrEvents()
    {
        var joinedAt = T;
        var activatedAt = T.AddHours(1);
        var leftAt = T.AddHours(2);

        var membership = Membership.Rehydrate(9, User, 5, joinedAt, activatedAt, leftAt, 42);

        Assert.Equal(9, membership.Id.Value);
        Assert.Equal(User, membership.UserId);
        Assert.Equal(5, membership.CommunityId.Value);
        Assert.Equal(joinedAt, membership.JoinedAt);
        Assert.Equal(activatedAt, membership.ActivatedAt);
        Assert.Equal(leftAt, membership.LeftAt);
        Assert.False(membership.IsJoined);
        Assert.Equal(42, membership.RowVersion);
        Assert.Empty(membership.DomainEvents);
    }
}
