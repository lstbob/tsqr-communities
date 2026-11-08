namespace TSQR.Communities.Domain.Aggregates.CityAggregate;

public sealed class CityId(int value) : ValueObject, IIntegerId
{
    public int Value => value;
    protected override IEnumerable<object> GetEqualityComponents() { yield return value; }
    public override string ToString() => value.ToString();
}
