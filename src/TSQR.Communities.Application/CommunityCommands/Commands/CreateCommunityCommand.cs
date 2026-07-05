namespace TSQR.Communities.Application.CommunityCommands;

public record CreateCommunityCommand(int NeighbourhoodId, string Name, string Description, string? ContactEmail, string? ContactPhone);

public sealed class CreateCommunityCommandHandler(IRepository<Community, CommunityId> repository)
    : IInteractor<CreateCommunityCommand, Result<CommunityId>>
{
    public async Task<Result<CommunityId>> ExecuteAsync(CreateCommunityCommand command, CancellationToken ct = default)
    {
        var community = new Community(command.NeighbourhoodId, command.Name, command.Description, command.ContactEmail, command.ContactPhone);
        community.Confirm();
        await repository.AddAsync(community, ct);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return community.Id;
    }
}
