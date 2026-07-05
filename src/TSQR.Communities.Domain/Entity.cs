namespace TSQR.Communities.Domain;

public abstract class Entity
{
    private List<IDomainEvent> _domainEvents = [];
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();
    public void AddDomainEvent(IDomainEvent eventItem) { _domainEvents ??= []; _domainEvents.Add(eventItem); }
    public void RemoveDomainEvent(IDomainEvent eventItem) { _domainEvents?.Remove(eventItem); }
    public void ClearDomainEvents() { _domainEvents?.Clear(); }
}

public abstract class Entity<TId>(TId id) : Entity where TId : notnull, ValueObject
{
    private TId _id = id;
    public TId Id => _id;
    internal void SetAssignedId(TId id) { _id = id; }
    public bool IsTransient() => Id.Equals(default(TId));
    public override bool Equals(object? obj) { return obj is Entity<TId> other && Id.Equals(other.Id); }
    public override int GetHashCode() => Id.GetHashCode();
    public static bool operator ==(Entity<TId> left, Entity<TId> right) => Equals(left, right);
    public static bool operator !=(Entity<TId> left, Entity<TId> right) => !Equals(left, right);
}
