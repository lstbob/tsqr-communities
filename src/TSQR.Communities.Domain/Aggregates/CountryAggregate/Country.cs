namespace TSQR.Communities.Domain.Aggregates.CountryAggregate;

public sealed class Country : Entity<CountryId>, IAggregateRoot
{
    public string Name { get; private set; }
    public string Code { get; private set; }

    private Country() : base(default!) { Name = null!; Code = null!; }

    public Country(string name, string code) : base(new CountryId(0))
    {
        Name = name;
        Code = code.ToUpperInvariant();
    }

    public void Update(string name, string code)
    {
        Name = name;
        Code = code.ToUpperInvariant();
    }
}
