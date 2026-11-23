namespace TSQR.Communities.Application.CommunityCommands;

public record ConfirmCommunityCommand(int Id);

public sealed class ConfirmCommunityCommandHandler(IRepository<Community, CommunityId> repository)
    : IInteractor<ConfirmCommunityCommand, Result>
{
    public async Task<Result> ExecuteAsync(ConfirmCommunityCommand command, CancellationToken ct = default)
    {
        var community = await repository.GetByIdAsync(new CommunityId(command.Id), ct);
        if (community is null)
            return Result.Failure(new NotFoundError("NotFound", "Community not found."));
        var transition = community.Confirm();
        if (transition.IsFailure)
            return transition;

        repository.Update(community);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
