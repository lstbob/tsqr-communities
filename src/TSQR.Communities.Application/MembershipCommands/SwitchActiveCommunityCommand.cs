namespace TSQR.Communities.Application.MembershipCommands;

public record SwitchActiveCommunityCommand(Guid UserId, int CommunityId);

public sealed class SwitchActiveCommunityCommandHandler(
    IMembershipRepository repository,
    ICommunityQueries communities,
    IDomainEventDispatcher dispatcher,
    TimeProvider clock)
    : IInteractor<SwitchActiveCommunityCommand, Result<MembershipResult>>
{
    public async Task<Result<MembershipResult>> ExecuteAsync(SwitchActiveCommunityCommand command, CancellationToken ct = default)
    {
        var membership = await repository.GetAsync(command.UserId, new CommunityId(command.CommunityId), ct);
        if (membership is null || !membership.IsJoined)
            return Result<MembershipResult>.Failure(new NotFoundError("MembershipNotFound", "The user is not a member of this community."));

        var community = await communities.GetCommunityByIdAsync(command.CommunityId, ct);
        if (community is null || community.Status != (int)CommunityStatus.Active)
            return Result<MembershipResult>.Failure(new DomainError("CommunityNotActive", "The community is not active."));

        var activated = membership.Activate(clock.GetUtcNow().UtcDateTime);
        if (activated.IsFailure)
            return Result<MembershipResult>.Failure(activated.Error);

        repository.Update(membership);
        await dispatcher.DispatchAsync(membership.DomainEvents, ct);
        membership.ClearDomainEvents();
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return Result<MembershipResult>.Success(new MembershipResult(command.CommunityId, true));
    }
}
