namespace TSQR.Communities.E2E.Support;

public sealed class MembershipState
{
    public Dictionary<string, int> Communities { get; } = new(StringComparer.Ordinal);
}
