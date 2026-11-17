namespace TSQR.Communities.Application.CommunityCommands;

public record QuickRegisterCommunityCommand(
    string CountryName, string CityName, string NeighbourhoodName,
    string Name, string Description, string? ContactEmail, string? ContactPhone);

public sealed class QuickRegisterCommunityCommandHandler(
    ILocationRepository locationRepository,
    IRepository<Community, CommunityId> communityRepo,
    ICommunitySlugQueries slugQueries)
    : IInteractor<QuickRegisterCommunityCommand, Result<CommunityId>>
{
    public async Task<Result<CommunityId>> ExecuteAsync(QuickRegisterCommunityCommand command, CancellationToken ct = default)
    {
        var countryName = command.CountryName.Trim();
        var cityName = command.CityName.Trim();
        var neighbourhoodName = command.NeighbourhoodName.Trim();

        if (countryName.Length == 0 || cityName.Length == 0 || neighbourhoodName.Length == 0)
            return Result<CommunityId>.Failure(new ValidationError("InvalidLocation", "Country, city and neighbourhood are required."));

        var slug = SlugGenerator.Generate(command.Name);
        if (await slugQueries.SlugExistsAsync(slug, ct))
            return Result<CommunityId>.Failure(new ValidationError(
                "SlugAlreadyExists",
                $"A community with the slug '{slug}' already exists."));

        // The location repository finds or creates the hierarchy and returns
        // one aggregate. The community insert shares the same scoped unit of
        // work, so the whole registration commits once at the end.
        var locationResult = await locationRepository.EnsureAsync(
            countryName, cityName, neighbourhoodName, ct);
        if (locationResult.IsFailure)
            return Result<CommunityId>.Failure(locationResult.Error);

        var community = new Community(
            locationResult.Value.Neighbourhood.Id,
            command.Name,
            command.Description,
            command.ContactEmail,
            command.ContactPhone);

        await communityRepo.AddAsync(community, ct);
        await communityRepo.UnitOfWork.SaveChangesAsync(ct);
        return community.Id;
    }
}
