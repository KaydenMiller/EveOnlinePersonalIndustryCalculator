using System.ComponentModel.DataAnnotations.Schema;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Entities.Ids;
using NodaTime;

namespace EveOnline.Industry.Domain.Aggregates;

[Table("characters")]
public class Character : AggregateRoot<Guid>
{
    [Column("character_id")]
    public CharacterId EsiCharacterId { get; set; }
    [Column("name")]
    public string Name { get; set; }
    
    public User AssociatedUser { get; set; }

    public Character()
    {
    }

    public Character(Guid? id = null) : base(id ?? Guid.CreateVersion7())
    {
    } 

    public void UpdateTokens(
        Instant issuedAt,
        Instant expiresAt,
        string accessToken,
        string refreshToken)
    {
        AssociatedUser.IssuedAt = issuedAt;
        AssociatedUser.ExpiresAt = expiresAt;
        AssociatedUser.AccessToken = accessToken;
        AssociatedUser.RefreshToken = refreshToken;
    }
}

[Table("user")]
public class User : Entity<int>
{
    [Column("token_expired_at")]
    public Instant ExpiresAt { get; set; }
    
    [Column("token_issued_at")]
    public Instant IssuedAt { get; set; }
    
    [Column("access_token")]
    public string AccessToken { get; set; }

    [Column("refresh_token")]
    public string RefreshToken { get; set; }
    
    [Column("character_id")]
    public int CharacterId { get; set; }
    public Character Character { get; set; }
}