namespace TSQR.Communities.Domain.Aggregates.CommunityAggregate;

public sealed class Community : Entity<CommunityId>, IAggregateRoot
{
    public int NeighbourhoodId { get; private set; }
    public string Name { get; private set; }
    public string Slug { get; private set; }
    public string Description { get; private set; }
    public string? ContactEmail { get; private set; }
    public string? ContactPhone { get; private set; }
    public CommunityStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Community() : base(default!) { Name = null!; Slug = null!; Description = null!; }

    public Community(int neighbourhoodId, string name, string description, string? contactEmail, string? contactPhone)
        : base(new CommunityId(0))
    {
        NeighbourhoodId = neighbourhoodId;
        Name = name;
        Slug = GenerateSlug(name);
        Description = description;
        ContactEmail = contactEmail;
        ContactPhone = contactPhone;
        Status = CommunityStatus.PendingConfirmation;
        CreatedAt = DateTime.UtcNow;
    }

    public void Confirm() { Status = CommunityStatus.Active; }
    public void Suspend() { Status = CommunityStatus.Suspended; }
    public void Archive() { Status = CommunityStatus.Archived; }
    public void UpdateDetails(string name, string description, string? contactEmail, string? contactPhone)
    {
        Name = name;
        Slug = GenerateSlug(name);
        Description = description;
        ContactEmail = contactEmail;
        ContactPhone = contactPhone;
    }

    private static string GenerateSlug(string name) =>
        name.ToLowerInvariant().Replace(' ', '-').Replace("--", "-");
}
