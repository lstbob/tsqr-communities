namespace TSQR.Communities.Domain;

public interface IUnitOfWork { Task<int> SaveChangesAsync(CancellationToken cancellationToken = default); }
