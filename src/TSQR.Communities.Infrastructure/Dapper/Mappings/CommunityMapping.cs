namespace TSQR.Communities.Infrastructure.Dapper.Mappings;

public sealed class CommunityMapping : ISqlEntityMapping<Community>
{
    public string TableName => "Communities";
    public string InsertSql => "INSERT INTO Communities (NeighbourhoodId, Name, Slug, Description, ContactEmail, ContactPhone, Status, CreatedAt) VALUES (@NeighbourhoodId, @Name, @Slug, @Description, @ContactEmail, @ContactPhone, @Status, @CreatedAt) RETURNING Id";
    public string UpdateSql => "UPDATE Communities SET Name = @Name, Slug = @Slug, Description = @Description, ContactEmail = @ContactEmail, ContactPhone = @ContactPhone, Status = @Status WHERE Id = @Id";
    public string DeleteSql => "DELETE FROM Communities WHERE Id = @Id";

    public async Task<Community?> GetByIdAsync(ISqlConnection db, int id)
    {
        return await db.QuerySingleOrDefaultAsync<Community>("SELECT * FROM Communities WHERE Id = @Id", new { Id = id });
    }

    public object ToInsertParameters(Community entity) => new
    {
        entity.NeighbourhoodId,
        entity.Name,
        entity.Slug,
        entity.Description,
        entity.ContactEmail,
        entity.ContactPhone,
        Status = (int)entity.Status,
        entity.CreatedAt
    };

    public object ToUpdateParameters(Community entity) => new
    {
        Id = entity.Id.Value,
        entity.Name,
        entity.Slug,
        entity.Description,
        entity.ContactEmail,
        entity.ContactPhone,
        Status = (int)entity.Status
    };
}
