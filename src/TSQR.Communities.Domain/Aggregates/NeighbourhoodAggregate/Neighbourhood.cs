namespace TSQR.Communities.Domain.Aggregates.NeighbourhoodAggregate;

public sealed class Neighbourhood : Entity<NeighbourhoodId>, IAggregateRoot
{
    public string Name { get; private set; }
    public int CityId { get; private set; }

    private Neighbourhood() : base(default!) { Name = null!; }

    public Neighbourhood(string name, int cityId) : base(new NeighbourhoodId(0))
    {
        Name = name;
        CityId = cityId;
    }

    public void Update(string name) { Name = name; }
}
