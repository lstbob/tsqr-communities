namespace TSQR.Communities.Infrastructure.Dapper.Repositories;

public sealed class MembershipRepository(ISqlUnitOfWork uow) : IMembershipRepository
{
    private const string UniqueViolation = "23505";
    private const string TableName = "CommunityMemberships";

    public IUnitOfWork UnitOfWork => uow;

    public async Task<Membership?> GetAsync(
        Guid userId,
        CommunityId communityId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var row = await uow.Connection.QuerySingleOrDefaultAsync<MembershipRow>(
            @"SELECT Id, UserId, CommunityId, JoinedAt, ActivatedAt, LeftAt,
                     xmin::text::bigint AS RowVersion
              FROM CommunityMemberships
              WHERE UserId = @UserId AND CommunityId = @CommunityId",
            new { UserId = userId, CommunityId = communityId.Value });

        return row is null
            ? null
            : Membership.Rehydrate(
                row.Id, row.UserId, row.CommunityId, row.JoinedAt, row.ActivatedAt, row.LeftAt, row.RowVersion);
    }

    public async Task AddAsync(Membership membership, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        InsertedRow? inserted;
        try
        {
            inserted = await uow.Connection.QuerySingleOrDefaultAsync<InsertedRow>(
                @"INSERT INTO CommunityMemberships (UserId, CommunityId, JoinedAt, ActivatedAt, LeftAt)
                  VALUES (@UserId, @CommunityId, @JoinedAt, @ActivatedAt, @LeftAt)
                  RETURNING Id, xmin::text::bigint AS RowVersion",
                new
                {
                    membership.UserId,
                    CommunityId = membership.CommunityId.Value,
                    membership.JoinedAt,
                    membership.ActivatedAt,
                    membership.LeftAt,
                });
        }
        catch (PostgresException ex) when (ex.SqlState == UniqueViolation)
        {
            throw new ConcurrencyConflictException(TableName);
        }

        membership.SetAssignedId(new MembershipId(inserted!.Id));
        membership.SetRowVersion(inserted.RowVersion);
    }

    public void Update(Membership membership)
    {
        var newRowVersion = uow.Connection.ExecuteScalar<long?>(
            @"UPDATE CommunityMemberships
              SET JoinedAt = @JoinedAt, ActivatedAt = @ActivatedAt, LeftAt = @LeftAt
              WHERE Id = @Id AND xmin::text::bigint = @RowVersion
              RETURNING xmin::text::bigint",
            new
            {
                Id = membership.Id.Value,
                membership.JoinedAt,
                membership.ActivatedAt,
                membership.LeftAt,
                membership.RowVersion,
            });

        if (newRowVersion is null or 0)
            throw new ConcurrencyConflictException(TableName);

        membership.SetRowVersion(newRowVersion.Value);
    }

    private sealed record MembershipRow(
        int Id,
        Guid UserId,
        int CommunityId,
        DateTime JoinedAt,
        DateTime ActivatedAt,
        DateTime? LeftAt,
        long RowVersion);

    private sealed record InsertedRow(int Id, long RowVersion);
}
