namespace TSQR.Communities.Domain.Aggregates.CommunityAggregate;

public sealed class Community : Entity<CommunityId>, IAggregateRoot
{
    public NeighbourhoodId NeighbourhoodId { get; private set; }
    public string Name { get; private set; }
    public string Slug { get; private set; }
    public string Description { get; private set; }
    public string? ContactEmail { get; private set; }
    public string? ContactPhone { get; private set; }
    public CommunityStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Community() : base(default!)
    {
        NeighbourhoodId = null!;
        Name = null!;
        Slug = null!;
        Description = null!;
    }

    public Community(NeighbourhoodId neighbourhoodId, string name, string description, string? contactEmail, string? contactPhone)
        : base(new CommunityId(0))
    {
        ArgumentNullException.ThrowIfNull(neighbourhoodId);
        if (neighbourhoodId.Value <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(neighbourhoodId),
                "A community must reference an existing neighbourhood.");

        NeighbourhoodId = neighbourhoodId;
        Name = name;
        Slug = GenerateSlug(name);
        Description = description;
        ContactEmail = contactEmail;
        ContactPhone = contactPhone;
        Status = CommunityStatus.PendingConfirmation;
        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Restores persisted values when the aggregate is rehydrated. New
    /// communities still go through the public constructor and start in
    /// <see cref="CommunityStatus.PendingConfirmation"/>.
    /// </summary>
    internal void SetPersistedState(string slug, CommunityStatus status, DateTime createdAt)
    {
        Slug = slug;
        Status = status;
        CreatedAt = createdAt;
    }

    public void Confirm() { Status = CommunityStatus.Active; }
    public void Suspend() { Status = CommunityStatus.Suspended; }
    public void Archive() { Status = CommunityStatus.Archived; }
    public void UpdateDetails(string name, string description, string? contactEmail, string? contactPhone)
    {
        Name = name;
        Description = description;
        ContactEmail = contactEmail;
        ContactPhone = contactPhone;
    }

    private static string GenerateSlug(string name) =>
        name.ToLowerInvariant().Replace(' ', '-').Replace("--", "-");
}
