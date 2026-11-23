namespace TSQR.Communities.Application.CommunityCommands;

public record ArchiveCommunityCommand(int Id);

public sealed class ArchiveCommunityCommandHandler(IRepository<Community, CommunityId> repository)
    : IInteractor<ArchiveCommunityCommand, Result>
{
    public async Task<Result> ExecuteAsync(ArchiveCommunityCommand command, CancellationToken ct = default)
    {
        var community = await repository.GetByIdAsync(new CommunityId(command.Id), ct);
        if (community is null)
            return Result.Failure(new NotFoundError("NotFound", "Community not found."));

        var transition = community.Archive();
        if (transition.IsFailure)
            return transition;

        repository.Update(community);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
