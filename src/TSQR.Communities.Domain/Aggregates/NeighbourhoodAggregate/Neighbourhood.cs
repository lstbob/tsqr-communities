namespace TSQR.Communities.Domain.Aggregates.NeighbourhoodAggregate;

public sealed class Neighbourhood : Entity<NeighbourhoodId>, IAggregateRoot
{
    public string Name { get; private set; }
    public CityId CityId { get; private set; }

    private Neighbourhood() : base(default!) { Name = null!; CityId = null!; }

    public Neighbourhood(string name, CityId cityId) : base(new NeighbourhoodId(0))
    {
        ArgumentNullException.ThrowIfNull(cityId);
        if (cityId.Value <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(cityId),
                "A neighbourhood must reference an existing city.");

        Name = name;
        CityId = cityId;
    }

    public void Update(string name) { Name = name; }
}
