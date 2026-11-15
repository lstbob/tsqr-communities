namespace TSQR.Communities.Domain.Aggregates.CityAggregate;

public sealed class City : Entity<CityId>, IAggregateRoot
{
    public string Name { get; private set; }
    public CountryId CountryId { get; private set; }

    private City() : base(default!) { Name = null!; CountryId = null!; }

    public City(string name, CountryId countryId) : base(new CityId(0))
    {
        ArgumentNullException.ThrowIfNull(countryId);
        if (countryId.Value <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(countryId),
                "A city must reference an existing country.");

        Name = name;
        CountryId = countryId;
    }

    public void Update(string name) { Name = name; }
}
