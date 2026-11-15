namespace TSQR.Communities.Application.CityCommands;

public record CreateCityCommand(string Name, int CountryId);

public sealed class CreateCityCommandHandler(IRepository<City, CityId> repository)
    : IInteractor<CreateCityCommand, Result<CityId>>
{
    public async Task<Result<CityId>> ExecuteAsync(CreateCityCommand command, CancellationToken ct = default)
    {
        if (command.CountryId <= 0)
            return Result<CityId>.Failure(
                new ValidationError(nameof(command.CountryId), "A valid country id is required."));

        var city = new City(command.Name, new CountryId(command.CountryId));
        await repository.AddAsync(city, ct);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return city.Id;
    }
}
