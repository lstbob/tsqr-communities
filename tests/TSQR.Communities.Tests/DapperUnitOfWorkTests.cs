using System.Data;
using Npgsql;
using TSQR.Communities.Infrastructure.Dapper;

namespace TSQR.Communities.Tests;

public sealed class DapperUnitOfWorkTests
{
    [Fact]
    public async Task SaveChangesAsync_WhenCommitFails_ThrowsAndDoesNotRetry()
    {
        var (connection, transaction) = CreateFakes();
        transaction.CommitException = new NpgsqlException("boom", new IOException());
        var uow = new DapperUnitOfWork(connection);
        _ = uow.Connection;

        await Assert.ThrowsAsync<NpgsqlException>(() => uow.SaveChangesAsync());

        Assert.Equal(1, connection.BeginTransactionCalls);
        Assert.Equal(1, transaction.CommitCalls);
    }

    [Fact]
    public async Task SaveChangesAsync_WhenCommitSucceeds_CommitsOnceAndReturnsZero()
    {
        var (connection, transaction) = CreateFakes();
        var uow = new DapperUnitOfWork(connection);
        _ = uow.Connection;

        var result = await uow.SaveChangesAsync();

        Assert.Equal(0, result);
        Assert.Equal(1, transaction.CommitCalls);
        Assert.Equal(1, transaction.DisposeCalls);
    }

    [Fact]
    public async Task SaveChangesAsync_WithoutTransaction_DoesNothing()
    {
        var (connection, transaction) = CreateFakes();
        var uow = new DapperUnitOfWork(connection);

        var result = await uow.SaveChangesAsync();

        Assert.Equal(0, result);
        Assert.Equal(0, connection.BeginTransactionCalls);
        Assert.Equal(0, transaction.CommitCalls);
    }

    [Fact]
    public async Task Dispose_AfterFailedCommit_RollsBackTransaction()
    {
        var (connection, transaction) = CreateFakes();
        transaction.CommitException = new NpgsqlException("boom", new IOException());
        var uow = new DapperUnitOfWork(connection);
        _ = uow.Connection;
        await Assert.ThrowsAsync<NpgsqlException>(() => uow.SaveChangesAsync());

        uow.Dispose();

        Assert.Equal(1, transaction.RollbackCalls);
    }

    [Fact]
    public async Task SaveChangesAsync_WithCancelledToken_Throws()
    {
        var (connection, transaction) = CreateFakes();
        var uow = new DapperUnitOfWork(connection);
        _ = uow.Connection;
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => uow.SaveChangesAsync(cts.Token));

        Assert.Equal(0, transaction.CommitCalls);
    }

    private static (FakeConnection Connection, FakeTransaction Transaction) CreateFakes()
    {
        var transaction = new FakeTransaction();
        return (new FakeConnection(transaction), transaction);
    }

    private sealed class FakeTransaction : IDbTransaction
    {
        public Exception? CommitException { get; set; }
        public int CommitCalls { get; private set; }
        public int RollbackCalls { get; private set; }
        public int DisposeCalls { get; private set; }

        public IDbConnection? Connection => null;
        public IsolationLevel IsolationLevel => IsolationLevel.ReadCommitted;

        public void Commit()
        {
            CommitCalls++;
            if (CommitException is not null) throw CommitException;
        }

        public void Rollback() => RollbackCalls++;
        public void Dispose() => DisposeCalls++;
    }

    private sealed class FakeConnection(FakeTransaction transaction) : IDbConnection
    {
        public int BeginTransactionCalls { get; private set; }

        [System.Diagnostics.CodeAnalysis.AllowNull]
        public string ConnectionString { get; set; } = string.Empty;
        public int ConnectionTimeout => 0;
        public string Database => string.Empty;
        public ConnectionState State { get; private set; } = ConnectionState.Closed;

        public IDbTransaction BeginTransaction()
        {
            BeginTransactionCalls++;
            return transaction;
        }

        public IDbTransaction BeginTransaction(IsolationLevel il) => BeginTransaction();
        public void ChangeDatabase(string databaseName) { }
        public void Close() => State = ConnectionState.Closed;
        public IDbCommand CreateCommand() => throw new NotSupportedException();
        public void Open() => State = ConnectionState.Open;
        public void Dispose() => State = ConnectionState.Closed;
    }
}
