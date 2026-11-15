using TSQR.Communities.Domain.ValueObjects;

namespace TSQR.Communities.Domain.Aggregates.CountryAggregate;

public sealed class Country : Entity<CountryId>, IAggregateRoot
{
    public string Name { get; private set; }
    public CountryCode Code { get; private set; }

    private Country() : base(default!) { Name = null!; Code = null!; }

    public Country(string name, CountryCode code) : base(new CountryId(0))
    {
        ArgumentNullException.ThrowIfNull(code);

        Name = name;
        Code = code;
    }

    public void Update(string name, CountryCode code)
    {
        ArgumentNullException.ThrowIfNull(code);

        Name = name;
        Code = code;
    }
}
