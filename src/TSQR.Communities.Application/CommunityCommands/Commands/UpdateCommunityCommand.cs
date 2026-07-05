namespace TSQR.Communities.Application.CommunityCommands;

public record UpdateCommunityCommand(int Id, string Name, string Description, string? ContactEmail, string? ContactPhone);

public sealed class UpdateCommunityCommandHandler(IRepository<Community, CommunityId> repository)
    : IInteractor<UpdateCommunityCommand, Result>
{
    public async Task<Result> ExecuteAsync(UpdateCommunityCommand command, CancellationToken ct = default)
    {
        var community = await repository.GetByIdAsync(new CommunityId(command.Id), ct);
        if (community is null)
            return Result.Failure(new NotFoundError("NotFound", "Community not found."));
        community.UpdateDetails(command.Name, command.Description, command.ContactEmail, command.ContactPhone);
        repository.Update(community);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
