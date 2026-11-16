namespace TSQR.Communities.Domain.Aggregates.LocationAggregate;

/// <summary>
/// Aggregate root for a complete country/city/neighbourhood path. The
/// geography entities are owned by this aggregate rather than being
/// independent aggregate roots.
/// </summary>
public sealed class Location : Entity<NeighbourhoodId>, IAggregateRoot
{
    public Country Country { get; }
    public City City { get; }
    public Neighbourhood Neighbourhood { get; }

    private Location() : base(default!)
    {
        Country = null!;
        City = null!;
        Neighbourhood = null!;
    }

    public Location(Country country, City city, Neighbourhood neighbourhood)
        : base(GetNeighbourhoodId(neighbourhood))
    {
        ArgumentNullException.ThrowIfNull(country);
        ArgumentNullException.ThrowIfNull(city);

        if (city.CountryId != country.Id)
            throw new ArgumentException(
                "The city must belong to the supplied country.",
                nameof(city));

        if (neighbourhood.CityId != city.Id)
            throw new ArgumentException(
                "The neighbourhood must belong to the supplied city.",
                nameof(neighbourhood));

        Country = country;
        City = city;
        Neighbourhood = neighbourhood;
    }

    private static NeighbourhoodId GetNeighbourhoodId(Neighbourhood? neighbourhood) =>
        neighbourhood?.Id ?? throw new ArgumentNullException(nameof(neighbourhood));
}
