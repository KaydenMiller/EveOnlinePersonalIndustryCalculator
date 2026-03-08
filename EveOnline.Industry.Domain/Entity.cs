using System.ComponentModel.DataAnnotations.Schema;
using NodaTime;
using NodaTime.Extensions;

namespace EveOnline.Industry.Domain;

public abstract class Entity<TId> where TId : struct, IEquatable<TId>
{
    [Column("id")]
    public TId Id { get; }

    [Column("created_at")]
    public Instant CreatedAt { get; protected set; }

    [Column("updated_at")]
    public Instant UpdatedAt { get; protected set; }

    public Entity()
    {
    }

    protected Entity(TId id)
    {
        Id = id;
        var creationTimestamp = DateTimeOffset.UtcNow.ToInstant();
        CreatedAt = creationTimestamp;
        UpdatedAt = creationTimestamp;
    }

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != GetType())
        {
            return false;
        }

        return ((Entity<TId>)obj).Id.Equals(Id);
    }

    public override int GetHashCode()
    {
        return Id.GetHashCode();
    }
}