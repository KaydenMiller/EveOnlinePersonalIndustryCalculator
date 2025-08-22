namespace EveOnline.Industry.Domain;

public abstract class AggregateRoot<TId> : Entity<TId> where TId : struct, IEquatable<TId>
{
}