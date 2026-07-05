namespace TSQR.Communities.Application.CityCommands;

public record CreateCityCommand(string Name, int CountryId);

public sealed class CreateCityCommandHandler(IRepository<City, CityId> repository)
    : IInteractor<CreateCityCommand, Result<CityId>>
{
    public async Task<Result<CityId>> ExecuteAsync(CreateCityCommand command, CancellationToken ct = default)
    {
        var city = new City(command.Name, command.CountryId);
        await repository.AddAsync(city, ct);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return city.Id;
    }
}
