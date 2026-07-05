namespace TSQR.Communities.Infrastructure.Dapper;

internal sealed class CountryIdHandler : SqlMapper.TypeHandler<CountryId>
{
    public override CountryId Parse(object value) => new((int)value);
    public override void SetValue(IDbDataParameter parameter, CountryId? value) =>
        parameter.Value = value?.Value;
}

internal sealed class CityIdHandler : SqlMapper.TypeHandler<CityId>
{
    public override CityId Parse(object value) => new((int)value);
    public override void SetValue(IDbDataParameter parameter, CityId? value) =>
        parameter.Value = value?.Value;
}

internal sealed class NeighbourhoodIdHandler : SqlMapper.TypeHandler<NeighbourhoodId>
{
    public override NeighbourhoodId Parse(object value) => new((int)value);
    public override void SetValue(IDbDataParameter parameter, NeighbourhoodId? value) =>
        parameter.Value = value?.Value;
}

internal sealed class CommunityIdHandler : SqlMapper.TypeHandler<CommunityId>
{
    public override CommunityId Parse(object value) => new((int)value);
    public override void SetValue(IDbDataParameter parameter, CommunityId? value) =>
        parameter.Value = value?.Value;
}

public static class TypeHandlerRegistrations
{
    private static bool _registered;
    private static readonly object Lock = new();

    public static void EnsureRegistered()
    {
        if (_registered) return;
        lock (Lock)
        {
            if (_registered) return;
            SqlMapper.AddTypeHandler(new CountryIdHandler());
            SqlMapper.AddTypeHandler(new CityIdHandler());
            SqlMapper.AddTypeHandler(new NeighbourhoodIdHandler());
            SqlMapper.AddTypeHandler(new CommunityIdHandler());
            _registered = true;
        }
    }
}
