namespace TSQR.Communities.Application.MembershipCommands;

public record LeaveCommunityCommand(Guid UserId, int CommunityId);

public sealed class LeaveCommunityCommandHandler(
    IMembershipRepository repository,
    IDomainEventDispatcher dispatcher,
    TimeProvider clock)
    : IInteractor<LeaveCommunityCommand, Result>
{
    public async Task<Result> ExecuteAsync(LeaveCommunityCommand command, CancellationToken ct = default)
    {
        var membership = await repository.GetAsync(command.UserId, new CommunityId(command.CommunityId), ct);
        if (membership is null)
            return Result.Failure(new NotFoundError("MembershipNotFound", "The user is not a member of this community."));

        var left = membership.Leave(clock.GetUtcNow().UtcDateTime);
        if (left.IsFailure)
            return left;

        repository.Update(membership);
        await dispatcher.DispatchAsync(membership.DomainEvents, ct);
        membership.ClearDomainEvents();
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
