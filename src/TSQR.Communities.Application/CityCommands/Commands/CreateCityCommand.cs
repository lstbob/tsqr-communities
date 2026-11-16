namespace TSQR.Communities.Application.CityCommands;

public record CreateCityCommand(string Name, int CountryId);

public sealed class CreateCityCommandHandler(ILocationRepository repository)
    : IInteractor<CreateCityCommand, Result<CityId>>
{
    public async Task<Result<CityId>> ExecuteAsync(CreateCityCommand command, CancellationToken ct = default)
    {
        if (command.CountryId <= 0)
            return Result<CityId>.Failure(
                new ValidationError(nameof(command.CountryId), "A valid country id is required."));

        var city = await repository.AddCityAsync(
            command.Name, new CountryId(command.CountryId), ct);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return city.Id;
    }
}
