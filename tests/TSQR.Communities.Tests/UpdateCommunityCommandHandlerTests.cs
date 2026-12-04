using TSQR.Common.Errors;
using TSQR.Common.Results;
using TSQR.Communities.Application.CommunityCommands;
using TSQR.Communities.Application.Security;
using TSQR.Communities.Domain.Aggregates.CommunityAggregate;
using TSQR.Communities.Domain.Aggregates.NeighbourhoodAggregate;

namespace TSQR.Communities.Tests;

public class UpdateCommunityCommandHandlerTests
{
    private const string OldName = "Old Name";
    private const string OldDescription = "Description";

    [Fact]
    public async Task A_caller_of_another_community_is_refused_and_nothing_is_saved()
    {
        var (uow, repository, community) = await CommunityTwoAsync();

        var result = await Handler(repository).ExecuteAsync(Command(community, new CommunityCaller(false, 1)));

        AssertForbiddenAndUnchanged(result, uow, community);
    }

    [Fact]
    public async Task A_caller_with_no_community_id_is_refused_and_nothing_is_saved()
    {
        var (uow, repository, community) = await CommunityTwoAsync();

        var result = await Handler(repository).ExecuteAsync(Command(community, new CommunityCaller(false, null)));

        AssertForbiddenAndUnchanged(result, uow, community);
    }

    [Fact]
    public async Task A_coordinator_of_the_community_updates_it()
    {
        var (uow, repository, community) = await CommunityTwoAsync();

        var result = await Handler(repository).ExecuteAsync(Command(community, new CommunityCaller(false, 2)));

        Assert.True(result.IsSuccess);
        Assert.Equal("Updated.", community.Description);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task A_platform_admin_updates_any_community()
    {
        var (uow, repository, community) = await CommunityTwoAsync();

        var result = await Handler(repository).ExecuteAsync(Command(community, new CommunityCaller(true, null)));

        Assert.True(result.IsSuccess);
        Assert.Equal("Updated.", community.Description);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task A_non_admin_caller_of_a_missing_community_is_refused()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Community, CommunityId>(uow);

        var result = await Handler(repository).ExecuteAsync(
            new UpdateCommunityCommand(99, "N", "D", null, null, new CommunityCaller(false, 1)));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<DomainError>(result.Error);
        Assert.Equal("Forbidden", error.Code);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task A_platform_admin_updating_a_missing_community_gets_not_found()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Community, CommunityId>(uow);

        var result = await Handler(repository).ExecuteAsync(
            new UpdateCommunityCommand(99, "N", "D", null, null, new CommunityCaller(true, null)));

        Assert.True(result.IsFailure);
        Assert.IsType<NotFoundError>(result.Error);
    }

    [Theory]
    [InlineData(true, null, 5, true)]
    [InlineData(true, 1, 5, true)]
    [InlineData(false, 5, 5, true)]
    [InlineData(false, 4, 5, false)]
    [InlineData(false, null, 5, false)]
    public void CanManage_allows_a_platform_admin_or_the_community_of_the_claim(
        bool isAdmin, int? claim, int target, bool expected) =>
        Assert.Equal(expected, new CommunityCaller(isAdmin, claim).CanManage(new CommunityId(target)));

    [Fact]
    public void The_forbidden_code_is_Forbidden() =>
        Assert.Equal("Forbidden", CommunityCaller.ForbiddenCode);

    private static UpdateCommunityCommandHandler Handler(FakeRepository<Community, CommunityId> repository) =>
        new(repository);

    private static UpdateCommunityCommand Command(Community community, CommunityCaller caller) =>
        new(community.Id.Value, "New Name", "Updated.", null, null, caller);

    private static async Task<(FakeUnitOfWork, FakeRepository<Community, CommunityId>, Community)> CommunityTwoAsync()
    {
        var uow = new FakeUnitOfWork();
        var repository = new FakeRepository<Community, CommunityId>(uow);
        await repository.AddAsync(NewCommunity());
        var community = NewCommunity();
        await repository.AddAsync(community);
        Assert.Equal(2, community.Id.Value);
        return (uow, repository, community);
    }

    private static void AssertForbiddenAndUnchanged(Result result, FakeUnitOfWork uow, Community community)
    {
        Assert.True(result.IsFailure);
        var error = Assert.IsType<DomainError>(result.Error);
        Assert.Equal("Forbidden", error.Code);
        Assert.Equal(OldName, community.Name);
        Assert.Equal(OldDescription, community.Description);
        Assert.Equal(0, uow.SaveCount);
    }

    private static Community NewCommunity() =>
        new(new NeighbourhoodId(7), OldName, OldDescription, "old@example.com", "123");
}
