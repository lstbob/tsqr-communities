namespace TSQR.Communities.Application.MembershipCommands;

public record JoinCommunityCommand(Guid UserId, int CommunityId);

public sealed class JoinCommunityCommandHandler(
    IMembershipRepository repository,
    ICommunityQueries communities,
    IDomainEventDispatcher dispatcher,
    TimeProvider clock)
    : IInteractor<JoinCommunityCommand, Result<MembershipResult>>
{
    public async Task<Result<MembershipResult>> ExecuteAsync(JoinCommunityCommand command, CancellationToken ct = default)
    {
        var community = await communities.GetCommunityByIdAsync(command.CommunityId, ct);
        if (community is null)
            return Result<MembershipResult>.Failure(new NotFoundError("CommunityNotFound", "Community not found."));
        if (community.Status != (int)CommunityStatus.Active)
            return Result<MembershipResult>.Failure(new DomainError("CommunityNotActive", "The community is not active."));

        var communityId = new CommunityId(command.CommunityId);
        var now = clock.GetUtcNow().UtcDateTime;
        var membership = await repository.GetAsync(command.UserId, communityId, ct);
        if (membership is null)
        {
            var created = Membership.Create(command.UserId, communityId, now);
            if (created.IsFailure)
                return Result<MembershipResult>.Failure(created.Error);
            membership = created.Value;
            await repository.AddAsync(membership, ct);
        }
        else
        {
            var rejoined = membership.Rejoin(now);
            if (rejoined.IsFailure)
                return Result<MembershipResult>.Failure(rejoined.Error);
            repository.Update(membership);
        }

        await dispatcher.DispatchAsync(membership.DomainEvents, ct);
        membership.ClearDomainEvents();
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return Result<MembershipResult>.Success(new MembershipResult(command.CommunityId, true));
    }
}
