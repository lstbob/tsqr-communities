namespace TSQR.Communities.Infrastructure.Dapper;

public interface ISqlUnitOfWork : IUnitOfWork
{
    ISqlConnection Connection { get; }
}
