using System.ComponentModel.DataAnnotations.Schema;

namespace EveOnline.Industry.Domain;

public abstract class AggregateRoot<TId> : Entity<TId> where TId : struct, IEquatable<TId>
{
    public AggregateRoot()
    {
    }

    public AggregateRoot(TId id) : base(id)
    {
    }
}