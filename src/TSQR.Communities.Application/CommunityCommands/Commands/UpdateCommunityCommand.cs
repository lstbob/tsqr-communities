using TSQR.Communities.Application.Security;

namespace TSQR.Communities.Application.CommunityCommands;

public record UpdateCommunityCommand(
    int Id, string Name, string Description, string? ContactEmail, string? ContactPhone, CommunityCaller Caller);

public sealed class UpdateCommunityCommandHandler(IRepository<Community, CommunityId> repository)
    : IInteractor<UpdateCommunityCommand, Result>
{
    public async Task<Result> ExecuteAsync(UpdateCommunityCommand command, CancellationToken ct = default)
    {
        var id = new CommunityId(command.Id);
        if (!command.Caller.CanManage(id))
            return Result.Failure(new DomainError(CommunityCaller.ForbiddenCode, "You may not update this community."));
        var community = await repository.GetByIdAsync(id, ct);
        if (community is null)
            return Result.Failure(new NotFoundError("NotFound", "Community not found."));
        community.UpdateDetails(command.Name, command.Description, command.ContactEmail, command.ContactPhone);
        repository.Update(community);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
