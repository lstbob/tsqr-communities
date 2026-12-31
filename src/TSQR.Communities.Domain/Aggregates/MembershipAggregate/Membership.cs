using CommunityId = TSQR.Communities.Domain.Aggregates.CommunityAggregate.CommunityId;

namespace TSQR.Communities.Domain.Aggregates.MembershipAggregate;

public sealed class Membership : Entity<MembershipId>, IAggregateRoot
{
    private const long TicksPerMicrosecond = TimeSpan.TicksPerMillisecond / 1000;

    public Guid UserId { get; private set; }
    public CommunityId CommunityId { get; private set; }
    public DateTime JoinedAt { get; private set; }
    public DateTime ActivatedAt { get; private set; }
    public DateTime? LeftAt { get; private set; }

    public bool IsJoined => LeftAt is null;

    private Membership() : base(default!)
    {
        CommunityId = null!;
    }

    private Membership(Guid userId, CommunityId communityId, DateTime joinedAt)
        : base(new MembershipId(0))
    {
        UserId = userId;
        CommunityId = communityId;
        JoinedAt = joinedAt;
        ActivatedAt = joinedAt;
    }

    public static Result<Membership> Create(Guid userId, CommunityId communityId, DateTime nowUtc)
    {
        if (userId == Guid.Empty)
            return new ValidationError(nameof(UserId), "A membership needs a user.");
        if (communityId is null || communityId.Value <= 0)
            return new ValidationError(nameof(CommunityId), "A membership needs an existing community.");
        if (nowUtc.Kind != DateTimeKind.Utc)
            return new ValidationError(nameof(nowUtc), "The membership time must be UTC.");

        var at = Truncate(nowUtc);
        var membership = new Membership(userId, communityId, at);
        membership.AddDomainEvent(new MembershipJoined(userId, communityId.Value, at));
        return membership;
    }

    public static Membership Rehydrate(
        int id,
        Guid userId,
        int communityId,
        DateTime joinedAt,
        DateTime activatedAt,
        DateTime? leftAt,
        long rowVersion)
    {
        var membership = new Membership(userId, new CommunityId(communityId), joinedAt)
        {
            ActivatedAt = activatedAt,
            LeftAt = leftAt,
        };
        membership.SetAssignedId(new MembershipId(id));
        membership.SetRowVersion(rowVersion);
        return membership;
    }

    public Result Rejoin(DateTime nowUtc)
    {
        if (IsJoined)
            return new ConflictError("AlreadyMember", "The user is already a member of this community.");

        var at = NextEventTime(nowUtc);
        LeftAt = null;
        JoinedAt = at;
        ActivatedAt = at;
        AddDomainEvent(new MembershipJoined(UserId, CommunityId.Value, at));
        return Result.Success();
    }

    public Result Activate(DateTime nowUtc)
    {
        if (!IsJoined)
            return NotMember();

        var at = NextEventTime(nowUtc);
        ActivatedAt = at;
        AddDomainEvent(new MembershipJoined(UserId, CommunityId.Value, at));
        return Result.Success();
    }

    public Result Leave(DateTime nowUtc)
    {
        if (!IsJoined)
            return NotMember();

        var at = NextEventTime(nowUtc);
        LeftAt = at;
        AddDomainEvent(new MembershipLeft(UserId, CommunityId.Value, at));
        return Result.Success();
    }

    private static NotFoundError NotMember() =>
        new("MembershipNotFound", "The user is not a member of this community.");

    private DateTime NextEventTime(DateTime nowUtc)
    {
        var latest = new[] { JoinedAt, ActivatedAt, LeftAt ?? DateTime.MinValue }.Max();
        var floor = latest.AddTicks(TicksPerMicrosecond);
        var now = Truncate(nowUtc);
        return now > floor ? now : floor;
    }

    private static DateTime Truncate(DateTime value) =>
        new(value.Ticks - value.Ticks % TicksPerMicrosecond, DateTimeKind.Utc);
}
