namespace TSQR.Communities.Infrastructure.Dapper.Mappings;

internal sealed record CommunityRow
{
    public int Id { get; init; }
    public int NeighbourhoodId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string? ContactEmail { get; init; }
    public string? ContactPhone { get; init; }
    public int Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public long RowVersion { get; init; }
}

public sealed class CommunityMapping : ISqlEntityMapping<Community>
{
    public string TableName => "Communities";

    public string InsertSql =>
        @"INSERT INTO Communities
              (NeighbourhoodId, Name, Slug, Description, ContactEmail, ContactPhone, Status, CreatedAt)
          VALUES
              (@NeighbourhoodId, @Name, @Slug, @Description, @ContactEmail, @ContactPhone, @Status, @CreatedAt)
          RETURNING Id";

    public string GetByIdSql =>
        @"SELECT Id, NeighbourhoodId, Name, Slug, Description, ContactEmail, ContactPhone,
                 CAST(Status AS INTEGER) AS Status, CreatedAt, xmin::text::bigint AS RowVersion
          FROM Communities
          WHERE Id = @Id AND DeletedAt IS NULL";

    public string UpdateSql =>
        @"UPDATE Communities
          SET Name = @Name, Description = @Description,
              ContactEmail = @ContactEmail, ContactPhone = @ContactPhone, Status = @Status
          WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion
          RETURNING xmin::text::bigint";

    public string DeleteSql =>
        @"UPDATE Communities
          SET DeletedAt = NOW(), DeletedBy = @DeletedBy
          WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion";

    public async Task<Community?> GetByIdAsync(ISqlConnection db, int id)
    {
        var row = await db.QuerySingleOrDefaultAsync<CommunityRow>(GetByIdSql, new { Id = id });
        if (row is null)
            return null;

        var community = new Community(
            new NeighbourhoodId(row.NeighbourhoodId),
            row.Name,
            row.Description,
            row.ContactEmail,
            row.ContactPhone);
        community.SetAssignedId(new CommunityId(row.Id));
        community.SetPersistedState(row.Slug, (CommunityStatus)row.Status, row.CreatedAt);
        community.SetRowVersion(row.RowVersion);
        return community;
    }

    public Task<long> GetRowVersionAsync(ISqlConnection db, int id) =>
        db.ExecuteScalarAsync<long>(
            "SELECT xmin::text::bigint FROM Communities WHERE Id = @Id",
            new { Id = id });

    public object ToInsertParameters(Community entity) => new
    {
        NeighbourhoodId = entity.NeighbourhoodId.Value,
        entity.Name,
        entity.Slug,
        entity.Description,
        entity.ContactEmail,
        entity.ContactPhone,
        Status = (int)entity.Status,
        entity.CreatedAt,
    };

    public object ToUpdateParameters(Community entity) => new
    {
        Id = entity.Id.Value,
        entity.Name,
        entity.Description,
        entity.ContactEmail,
        entity.ContactPhone,
        Status = (int)entity.Status,
        entity.RowVersion,
    };

    public object ToDeleteParameters(Community entity, string? deletedBy) => new
    {
        Id = entity.Id.Value,
        entity.RowVersion,
        DeletedBy = deletedBy,
    };
}
