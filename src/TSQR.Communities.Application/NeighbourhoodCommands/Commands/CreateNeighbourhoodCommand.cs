namespace TSQR.Communities.Application.NeighbourhoodCommands;

public record CreateNeighbourhoodCommand(string Name, int CityId);

public sealed class CreateNeighbourhoodCommandHandler(ILocationRepository repository)
    : IInteractor<CreateNeighbourhoodCommand, Result<NeighbourhoodId>>
{
    public async Task<Result<NeighbourhoodId>> ExecuteAsync(CreateNeighbourhoodCommand command, CancellationToken ct = default)
    {
        if (command.CityId <= 0)
            return Result<NeighbourhoodId>.Failure(
                new ValidationError(nameof(command.CityId), "A valid city id is required."));

        var neighbourhood = await repository.AddNeighbourhoodAsync(
            command.Name, new CityId(command.CityId), ct);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return neighbourhood.Id;
    }
}
