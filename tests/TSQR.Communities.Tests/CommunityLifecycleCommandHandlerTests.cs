using TSQR.Common.Errors;
using TSQR.Communities.Application.CommunityCommands;
using TSQR.Communities.Domain.Aggregates.CommunityAggregate;
using TSQR.Communities.Domain.Aggregates.NeighbourhoodAggregate;

namespace TSQR.Communities.Tests;

public class CommunityLifecycleCommandHandlerTests
{
    [Fact]
    public async Task Suspend_ActiveCommunity_Saves()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Community, CommunityId>(uow);
        var community = NewCommunity();
        Assert.True(community.Confirm().IsSuccess);
        await repository.AddAsync(community);

        var result = await new SuspendCommunityCommandHandler(repository)
            .ExecuteAsync(new SuspendCommunityCommand(community.Id.Value));

        Assert.True(result.IsSuccess);
        Assert.Equal(CommunityStatus.Suspended, community.Status);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task Suspend_PendingCommunity_ReturnsValidationErrorAndDoesNotSave()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Community, CommunityId>(uow);
        var community = NewCommunity();
        await repository.AddAsync(community);

        var result = await new SuspendCommunityCommandHandler(repository)
            .ExecuteAsync(new SuspendCommunityCommand(community.Id.Value));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(CommunityStatus.PendingConfirmation, community.Status);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task Archive_SuspendedCommunity_Saves()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Community, CommunityId>(uow);
        var community = NewCommunity();
        Assert.True(community.Confirm().IsSuccess);
        Assert.True(community.Suspend().IsSuccess);
        await repository.AddAsync(community);

        var result = await new ArchiveCommunityCommandHandler(repository)
            .ExecuteAsync(new ArchiveCommunityCommand(community.Id.Value));

        Assert.True(result.IsSuccess);
        Assert.Equal(CommunityStatus.Archived, community.Status);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task Confirm_ArchivedCommunity_ReturnsValidationErrorAndDoesNotSave()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Community, CommunityId>(uow);
        var community = NewCommunity();
        Assert.True(community.Confirm().IsSuccess);
        Assert.True(community.Archive().IsSuccess);
        await repository.AddAsync(community);

        var result = await new ConfirmCommunityCommandHandler(repository)
            .ExecuteAsync(new ConfirmCommunityCommand(community.Id.Value));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(CommunityStatus.Archived, community.Status);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task MissingCommunity_ReturnsNotFound()
    {
        var repository = new FakeRepository<Community, CommunityId>(new FakeUnitOfWork());

        var result = await new SuspendCommunityCommandHandler(repository)
            .ExecuteAsync(new SuspendCommunityCommand(99));

        Assert.True(result.IsFailure);
        Assert.IsType<NotFoundError>(result.Error);
    }

    private static Community NewCommunity() =>
        new(new NeighbourhoodId(7), "Old Name", "Description", "old@example.com", "123");
}
