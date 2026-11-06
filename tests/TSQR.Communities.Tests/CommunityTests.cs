using TSQR.Communities.Domain.Aggregates.CommunityAggregate;

namespace TSQR.Communities.Tests;

public class CommunityTests
{
    [Fact]
    public void Constructor_SetsPendingDefaultsAndGeneratesSlug()
    {
        var before = DateTime.UtcNow;

        var community = new Community(
            neighbourhoodId: 7,
            name: "Foo Bar",
            description: "A community",
            contactEmail: "hello@example.com",
            contactPhone: "123");

        var after = DateTime.UtcNow;

        Assert.Equal(7, community.NeighbourhoodId);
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
    public void StatusTransitions_SetExpectedStatuses()
    {
        var community = NewCommunity();

        community.Confirm();
        Assert.Equal(CommunityStatus.Active, community.Status);

        community.Suspend();
        Assert.Equal(CommunityStatus.Suspended, community.Status);

        community.Archive();
        Assert.Equal(CommunityStatus.Archived, community.Status);
    }

    [Fact]
    public void UpdateDetails_RegeneratesSlugAndPreservesLifecycleState()
    {
        var community = NewCommunity();
        var createdAt = community.CreatedAt;
        community.Archive();

        community.UpdateDetails("New Name", "Updated description", null, "456");

        Assert.Equal("New Name", community.Name);
        Assert.Equal("new-name", community.Slug);
        Assert.Equal("Updated description", community.Description);
        Assert.Null(community.ContactEmail);
        Assert.Equal("456", community.ContactPhone);
        Assert.Equal(CommunityStatus.Archived, community.Status);
        Assert.Equal(createdAt, community.CreatedAt);
        Assert.Equal(7, community.NeighbourhoodId);
    }

    private static Community NewCommunity() =>
        new(7, "Old Name", "Description", "old@example.com", "123");
}
