using TSQR.Common.Errors;
using TSQR.Communities.Domain.Aggregates.CommunityAggregate;
using TSQR.Communities.Domain.Aggregates.NeighbourhoodAggregate;

namespace TSQR.Communities.Tests;

public class CommunityTests
{
    [Fact]
    public void Constructor_SetsPendingDefaultsAndGeneratesSlug()
    {
        var before = DateTime.UtcNow;

        var community = new Community(
            neighbourhoodId: new NeighbourhoodId(7),
            name: "Foo Bar",
            description: "A community",
            contactEmail: "hello@example.com",
            contactPhone: "123");

        var after = DateTime.UtcNow;

        Assert.Equal(7, community.NeighbourhoodId.Value);
        Assert.Equal("Foo Bar", community.Name);
        Assert.Equal("foo-bar", community.Slug);
        Assert.Equal("A community", community.Description);
        Assert.Equal("hello@example.com", community.ContactEmail);
        Assert.Equal("123", community.ContactPhone);
        Assert.Equal(CommunityStatus.PendingConfirmation, community.Status);
        Assert.InRange(community.CreatedAt, before, after);
        Assert.Equal(DateTimeKind.Utc, community.CreatedAt.Kind);
    }

    [Fact]
    public void Constructor_GeneratesNormalizedSlug()
    {
        var community = new Community(
            new NeighbourhoodId(7), "  Café -- Communauté!! ", "Description", null, null);

        Assert.Equal("cafe-communaute", community.Slug);
    }

    [Fact]
    public void Constructor_RejectsDefaultNeighbourhoodId()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Community(new NeighbourhoodId(0), "Name", "Description", null, null));
    }

    [Fact]
    public void StatusTransitions_SetExpectedStatuses()
    {
        var community = NewCommunity();

        Assert.True(community.Confirm().IsSuccess);
        Assert.Equal(CommunityStatus.Active, community.Status);

        Assert.True(community.Suspend().IsSuccess);
        Assert.Equal(CommunityStatus.Suspended, community.Status);

        Assert.True(community.Archive().IsSuccess);
        Assert.Equal(CommunityStatus.Archived, community.Status);
    }

    [Theory]
    [InlineData(CommunityStatus.PendingConfirmation, true)]
    [InlineData(CommunityStatus.Suspended, true)]
    [InlineData(CommunityStatus.Active, false)]
    [InlineData(CommunityStatus.Archived, false)]
    public void Confirm_IsGuardedBySourceState(CommunityStatus source, bool expectedSuccess)
    {
        var community = CommunityIn(source);

        var result = community.Confirm();

        Assert.Equal(expectedSuccess, result.IsSuccess);
        Assert.Equal(
            expectedSuccess ? CommunityStatus.Active : source,
            community.Status);

        if (!expectedSuccess)
            Assert.IsType<ValidationError>(result.Error);
    }

    [Theory]
    [InlineData(CommunityStatus.Active, true)]
    [InlineData(CommunityStatus.PendingConfirmation, false)]
    [InlineData(CommunityStatus.Suspended, false)]
    [InlineData(CommunityStatus.Archived, false)]
    public void Suspend_IsGuardedBySourceState(CommunityStatus source, bool expectedSuccess)
    {
        var community = CommunityIn(source);

        var result = community.Suspend();

        Assert.Equal(expectedSuccess, result.IsSuccess);
        Assert.Equal(
            expectedSuccess ? CommunityStatus.Suspended : source,
            community.Status);

        if (!expectedSuccess)
            Assert.IsType<ValidationError>(result.Error);
    }

    [Theory]
    [InlineData(CommunityStatus.Active, true)]
    [InlineData(CommunityStatus.Suspended, true)]
    [InlineData(CommunityStatus.PendingConfirmation, false)]
    [InlineData(CommunityStatus.Archived, false)]
    public void Archive_IsGuardedBySourceState(CommunityStatus source, bool expectedSuccess)
    {
        var community = CommunityIn(source);

        var result = community.Archive();

        Assert.Equal(expectedSuccess, result.IsSuccess);
        Assert.Equal(
            expectedSuccess ? CommunityStatus.Archived : source,
            community.Status);

        if (!expectedSuccess)
            Assert.IsType<ValidationError>(result.Error);
    }

    [Fact]
    public void UpdateDetails_PreservesSlugAndLifecycleState()
    {
        var community = NewCommunity();
        var createdAt = community.CreatedAt;
        Assert.True(community.Confirm().IsSuccess);
        Assert.True(community.Archive().IsSuccess);

        community.UpdateDetails("New Name", "Updated description", null, "456");

        Assert.Equal("New Name", community.Name);
        Assert.Equal("old-name", community.Slug);
        Assert.Equal("Updated description", community.Description);
        Assert.Null(community.ContactEmail);
        Assert.Equal("456", community.ContactPhone);
        Assert.Equal(CommunityStatus.Archived, community.Status);
        Assert.Equal(createdAt, community.CreatedAt);
        Assert.Equal(7, community.NeighbourhoodId.Value);
    }

    private static Community CommunityIn(CommunityStatus status)
    {
        var community = NewCommunity();

        if (status == CommunityStatus.PendingConfirmation)
            return community;

        Assert.True(community.Confirm().IsSuccess);

        if (status == CommunityStatus.Active)
            return community;

        Assert.True(community.Suspend().IsSuccess);

        if (status == CommunityStatus.Suspended)
            return community;

        Assert.True(community.Archive().IsSuccess);
        return community;
    }

    private static Community NewCommunity() =>
        new(new NeighbourhoodId(7), "Old Name", "Description", "old@example.com", "123");
}
