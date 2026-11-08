namespace TSQR.Communities.Application.CommunityCommands;

public record QuickRegisterCommunityCommand(
    string CountryName, string CityName, string NeighbourhoodName,
    string Name, string Description, string? ContactEmail, string? ContactPhone);

public sealed class QuickRegisterCommunityCommandHandler(
    IRepository<Country, CountryId> countryRepo,
    IRepository<City, CityId> cityRepo,
    IRepository<Neighbourhood, NeighbourhoodId> neighbourhoodRepo,
    IRepository<Community, CommunityId> communityRepo,
    IGeographyQueries geography)
    : IInteractor<QuickRegisterCommunityCommand, Result<CommunityId>>
{
    public async Task<Result<CommunityId>> ExecuteAsync(QuickRegisterCommunityCommand command, CancellationToken ct = default)
    {
        var countryName = command.CountryName.Trim();
        var cityName = command.CityName.Trim();
        var neighbourhoodName = command.NeighbourhoodName.Trim();

        if (countryName.Length == 0 || cityName.Length == 0 || neighbourhoodName.Length == 0)
            return Result<CommunityId>.Failure(new ValidationError("InvalidLocation", "Country, city and neighbourhood are required."));

        // All repositories and GeographyQueries share the scoped ISqlUnitOfWork.
        // Keep the hierarchy and community inserts in one transaction and commit
        // once at the end, so a failure rolls the whole registration back.
        //
        // Find-or-create each level of the hierarchy so registrations for the same
        // place reuse the existing Country/City/Neighbourhood rather than duplicating them.
        var countryId = await geography.FindCountryIdByNameAsync(countryName, ct);
        if (countryId is null)
        {
            var code = new string(countryName.Where(char.IsLetter).Take(3).ToArray()).ToUpperInvariant();
            if (code.Length == 0) code = "N/A";
            var country = new Country(countryName, code);
            await countryRepo.AddAsync(country, ct);
            countryId = country.Id.Value;
        }

        var cityId = await geography.FindCityIdByNameAsync(countryId.Value, cityName, ct);
        if (cityId is null)
        {
            var city = new City(cityName, countryId.Value);
            await cityRepo.AddAsync(city, ct);
            cityId = city.Id.Value;
        }

        var neighbourhoodId = await geography.FindNeighbourhoodIdByNameAsync(cityId.Value, neighbourhoodName, ct);
        if (neighbourhoodId is null)
        {
            var neighbourhood = new Neighbourhood(neighbourhoodName, cityId.Value);
            await neighbourhoodRepo.AddAsync(neighbourhood, ct);
            neighbourhoodId = neighbourhood.Id.Value;
        }

        var community = new Community(neighbourhoodId.Value, command.Name, command.Description, command.ContactEmail, command.ContactPhone);
        await communityRepo.AddAsync(community, ct);
        await communityRepo.UnitOfWork.SaveChangesAsync(ct);
        return community.Id;
    }
}
