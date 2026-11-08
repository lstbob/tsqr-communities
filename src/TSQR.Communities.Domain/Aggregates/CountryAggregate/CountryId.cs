namespace TSQR.Communities.Domain.Aggregates.CountryAggregate;

public sealed class CountryId(int value) : ValueObject, IIntegerId
{
    public int Value => value;
    protected override IEnumerable<object> GetEqualityComponents() { yield return value; }
    public override string ToString() => value.ToString();
}
