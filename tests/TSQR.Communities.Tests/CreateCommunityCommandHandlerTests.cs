using TSQR.Common.Errors;
using TSQR.Communities.Application.CommunityCommands;
using TSQR.Communities.Domain.Aggregates.CommunityAggregate;

namespace TSQR.Communities.Tests;

public class CreateCommunityCommandHandlerTests
{
    [Fact]
    public async Task ExecuteAsync_CreatesConfirmedCommunityAndSaves()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Community, CommunityId>(uow);
        var slugs = new FakeCommunitySlugQueries();
        var handler = new CreateCommunityCommandHandler(repository, slugs);

        var result = await handler.ExecuteAsync(
            new CreateCommunityCommand(7, "Foo Bar", "A community", null, null));

        Assert.True(result.IsSuccess);
        var community = Assert.Single(repository.Items);
        Assert.Equal("foo-bar", community.Slug);
        Assert.Equal(CommunityStatus.Active, community.Status);
        Assert.Equal(1, uow.SaveCount);
        Assert.Equal(1, slugs.Calls);
    }

    [Fact]
    public async Task ExecuteAsync_InvalidNeighbourhood_ReturnsValidationError()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Community, CommunityId>(uow);
        var slugs = new FakeCommunitySlugQueries();
        var handler = new CreateCommunityCommandHandler(repository, slugs);

        var result = await handler.ExecuteAsync(
            new CreateCommunityCommand(0, "Foo Bar", "A community", null, null));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("NeighbourhoodId", error.Code);
        Assert.Empty(repository.Items);
        Assert.Equal(0, uow.SaveCount);
        Assert.Equal(0, slugs.Calls);
    }

    [Fact]
    public async Task ExecuteAsync_DuplicateSlug_ReturnsValidationErrorAndDoesNotSave()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Community, CommunityId>(uow);
        var slugs = new FakeCommunitySlugQueries();
        slugs.ExistingSlugs.Add("foo-bar");
        var handler = new CreateCommunityCommandHandler(repository, slugs);

        var result = await handler.ExecuteAsync(
            new CreateCommunityCommand(7, "Foo Bar", "A community", null, null));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("SlugAlreadyExists", error.Code);
        Assert.Empty(repository.Items);
        Assert.Equal(0, uow.SaveCount);
    }
}
