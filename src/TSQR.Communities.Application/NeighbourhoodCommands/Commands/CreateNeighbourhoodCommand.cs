namespace TSQR.Communities.Application.NeighbourhoodCommands;

public record CreateNeighbourhoodCommand(string Name, int CityId);

public sealed class CreateNeighbourhoodCommandHandler(IRepository<Neighbourhood, NeighbourhoodId> repository)
    : IInteractor<CreateNeighbourhoodCommand, Result<NeighbourhoodId>>
{
    public async Task<Result<NeighbourhoodId>> ExecuteAsync(CreateNeighbourhoodCommand command, CancellationToken ct = default)
    {
        var neighbourhood = new Neighbourhood(command.Name, command.CityId);
        await repository.AddAsync(neighbourhood, ct);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return neighbourhood.Id;
    }
}
