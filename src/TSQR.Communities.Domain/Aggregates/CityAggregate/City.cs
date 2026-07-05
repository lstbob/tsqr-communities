namespace TSQR.Communities.Domain.Aggregates.CityAggregate;

public sealed class City : Entity<CityId>, IAggregateRoot
{
    public string Name { get; private set; }
    public int CountryId { get; private set; }

    private City() : base(default!) { Name = null!; }

    public City(string name, int countryId) : base(new CityId(0))
    {
        Name = name;
        CountryId = countryId;
    }

    public void Update(string name) { Name = name; }
}
