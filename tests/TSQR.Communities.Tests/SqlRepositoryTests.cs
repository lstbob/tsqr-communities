using TSQR.Communities.Domain;
using TSQR.Communities.Infrastructure.Dapper;

namespace TSQR.Communities.Tests;

public sealed class SqlRepositoryTests
{
    [Fact]
    public async Task GetByIdAsync_ForwardsNumericIdToMapping()
    {
        var entity = new TestEntity(new TestId(42));
        var mapping = new FakeMapping { Entity = entity };
        var repository = CreateRepository(mapping, new FakeSqlConnection());

        var result = await repository.GetByIdAsync(new TestId(42));

        Assert.Same(entity, result);
        Assert.Equal(42, mapping.LastRequestedId);
    }

    [Fact]
    public async Task AddAsync_AssignsIdAndLoadsRowVersion()
    {
        var connection = new FakeSqlConnection { ScalarResult = 42 };
        var mapping = new FakeMapping { RowVersionResult = 17 };
        var repository = CreateRepository(mapping, connection);
        var entity = new TestEntity(new TestId(0));

        await repository.AddAsync(entity);

        Assert.Equal(42, entity.Id.Value);
        Assert.Equal(17, entity.RowVersion);
        Assert.Equal(mapping.InsertSql, connection.LastSql);
    }

    [Fact]
    public void Update_RefreshesRowVersionAndUsesMappingStatement()
    {
        var connection = new FakeSqlConnection { RowVersionResult = 23 };
        var mapping = new FakeMapping();
        var repository = CreateRepository(mapping, connection);
        var entity = new TestEntity(new TestId(1));

        repository.Update(entity);

        Assert.Equal(mapping.UpdateSql, connection.LastSql);
        Assert.Equal(23, entity.RowVersion);
        var parameters = Assert.IsType<UpdateParameters>(connection.LastParameters);
        Assert.Equal(1, parameters.Id);
    }

    [Fact]
    public void Update_WhenRowVersionDoesNotMatch_ThrowsConcurrencyConflict()
    {
        var connection = new FakeSqlConnection { RowVersionResult = 0 };
        var repository = CreateRepository(new FakeMapping(), connection);
        var entity = new TestEntity(new TestId(1));

        var exception = Assert.Throws<ConcurrencyConflictException>(
            () => repository.Update(entity));

        Assert.Equal("TestEntities", exception.EntityName);
    }

    [Fact]
    public void Delete_PassesAuditActorAndUsesSoftDeleteStatement()
    {
        var connection = new FakeSqlConnection { ExecuteResult = 1 };
        var mapping = new FakeMapping();
        var repository = CreateRepository(mapping, connection);
        var entity = new TestEntity(new TestId(7));

        repository.Delete(entity, "alice");

        Assert.Equal(mapping.DeleteSql, connection.LastSql);
        var parameters = Assert.IsType<DeleteParameters>(connection.LastParameters);
        Assert.Equal(7, parameters.Id);
        Assert.Equal("alice", parameters.DeletedBy);
    }

    [Fact]
    public void Delete_WhenNoRowMatches_ThrowsConcurrencyConflict()
    {
        var connection = new FakeSqlConnection { ExecuteResult = 0 };
        var repository = CreateRepository(new FakeMapping(), connection);
        var entity = new TestEntity(new TestId(7));

        var exception = Assert.Throws<ConcurrencyConflictException>(
            () => repository.Delete(entity));

        Assert.Equal("TestEntities", exception.EntityName);
    }

    private static SqlRepository<TestEntity, TestId> CreateRepository(
        FakeMapping mapping,
        FakeSqlConnection connection) =>
        new(new FakeSqlUnitOfWork(connection), mapping);

    private sealed class TestEntity(TestId id) : Entity<TestId>(id), IAggregateRoot;

    private sealed class TestId(int value) : ValueObject, IIntegerId
    {
        public int Value { get; } = value;

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Value;
        }
    }

    private sealed class FakeSqlUnitOfWork(ISqlConnection connection) : ISqlUnitOfWork
    {
        public ISqlConnection Connection { get; } = connection;

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(0);
    }

    private sealed class FakeSqlConnection : ISqlConnection
    {
        public object? ScalarResult { get; init; }
        public long RowVersionResult { get; init; } = 7;
        public int ExecuteResult { get; init; } = 1;
        public string? LastSql { get; private set; }
        public object? LastParameters { get; private set; }

        public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(Enumerable.Empty<T>());

        public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null) =>
            Task.FromResult(default(T));

        public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null)
        {
            Record(sql, parameters);
            return Task.FromResult(GetScalar<T>());
        }

        public Task<int> ExecuteAsync(string sql, object? parameters = null) =>
            Task.FromResult(ExecuteResult);

        public IEnumerable<T> Query<T>(string sql, object? parameters = null) => [];

        public T? QuerySingleOrDefault<T>(string sql, object? parameters = null) => default;

        public T ExecuteScalar<T>(string sql, object? parameters = null)
        {
            Record(sql, parameters);
            return GetScalar<T>();
        }

        public int Execute(string sql, object? parameters = null)
        {
            Record(sql, parameters);
            return ExecuteResult;
        }

        private void Record(string sql, object? parameters)
        {
            LastSql = sql;
            LastParameters = parameters;
        }

        private T GetScalar<T>() =>
            typeof(T) == typeof(long)
                ? (T)(object)RowVersionResult
                : (T)ScalarResult!;

        public void Dispose() { }
    }

    private sealed class FakeMapping : ISqlEntityMapping<TestEntity>
    {
        public TestEntity? Entity { get; init; }
        public int? LastRequestedId { get; private set; }
        public long RowVersionResult { get; init; } = 7;

        public string TableName => "TestEntities";
        public string InsertSql => "INSERT INTO TestEntities (Name) VALUES (@Name) RETURNING Id";
        public string GetByIdSql => "SELECT Id, Name, xmin::text::bigint AS RowVersion FROM TestEntities WHERE Id = @Id AND DeletedAt IS NULL";
        public string UpdateSql =>
            "UPDATE TestEntities SET Name = @Name WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion RETURNING xmin::text::bigint";
        public string DeleteSql =>
            "UPDATE TestEntities SET DeletedAt = NOW(), DeletedBy = @DeletedBy WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion";

        public Task<TestEntity?> GetByIdAsync(ISqlConnection db, int id)
        {
            LastRequestedId = id;
            return Task.FromResult(Entity);
        }

        public Task<long> GetRowVersionAsync(ISqlConnection db, int id) =>
            Task.FromResult(RowVersionResult);

        public object ToInsertParameters(TestEntity entity) => new InsertParameters(entity.Id.Value);

        public object ToUpdateParameters(TestEntity entity) =>
            new UpdateParameters(entity.Id.Value, entity.RowVersion);

        public object ToDeleteParameters(TestEntity entity, string? deletedBy) =>
            new DeleteParameters(entity.Id.Value, entity.RowVersion, deletedBy);
    }

    private sealed record InsertParameters(int Id);

    private sealed record UpdateParameters(int Id, long RowVersion);

    private sealed record DeleteParameters(int Id, long RowVersion, string? DeletedBy);
}
