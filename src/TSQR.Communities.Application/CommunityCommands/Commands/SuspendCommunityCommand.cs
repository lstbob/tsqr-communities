namespace TSQR.Communities.Application.CommunityCommands;

public record SuspendCommunityCommand(int Id);

public sealed class SuspendCommunityCommandHandler(IRepository<Community, CommunityId> repository)
    : IInteractor<SuspendCommunityCommand, Result>
{
    public async Task<Result> ExecuteAsync(SuspendCommunityCommand command, CancellationToken ct = default)
    {
        var community = await repository.GetByIdAsync(new CommunityId(command.Id), ct);
        if (community is null)
            return Result.Failure(new NotFoundError("NotFound", "Community not found."));

        var transition = community.Suspend();
        if (transition.IsFailure)
            return transition;

        repository.Update(community);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
