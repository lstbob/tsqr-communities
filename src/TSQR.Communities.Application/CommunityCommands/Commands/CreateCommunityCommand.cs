namespace TSQR.Communities.Application.CommunityCommands;

public record CreateCommunityCommand(int NeighbourhoodId, string Name, string Description, string? ContactEmail, string? ContactPhone);

public sealed class CreateCommunityCommandHandler(
    IRepository<Community, CommunityId> repository,
    ICommunitySlugQueries slugQueries)
    : IInteractor<CreateCommunityCommand, Result<CommunityId>>
{
    public async Task<Result<CommunityId>> ExecuteAsync(CreateCommunityCommand command, CancellationToken ct = default)
    {
        if (command.NeighbourhoodId <= 0)
            return Result<CommunityId>.Failure(
                new ValidationError(nameof(command.NeighbourhoodId), "A valid neighbourhood id is required."));

        var community = new Community(
            new NeighbourhoodId(command.NeighbourhoodId),
            command.Name,
            command.Description,
            command.ContactEmail,
            command.ContactPhone);

        var confirmResult = community.Confirm();
        if (confirmResult.IsFailure)
            return Result<CommunityId>.Failure(confirmResult.Error);

        if (await slugQueries.SlugExistsAsync(community.Slug, ct))
            return Result<CommunityId>.Failure(new ValidationError(
                "SlugAlreadyExists",
                $"A community with the slug '{community.Slug}' already exists."));

        await repository.AddAsync(community, ct);
        await repository.UnitOfWork.SaveChangesAsync(ct);
        return community.Id;
    }
}
