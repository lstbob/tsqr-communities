namespace TSQR.Communities.Domain.Aggregates.MembershipAggregate;

public sealed class MembershipId(int value) : ValueObject, IIntegerId
{
    public int Value => value;
    protected override IEnumerable<object> GetEqualityComponents() { yield return value; }
    public override string ToString() => value.ToString();
}
