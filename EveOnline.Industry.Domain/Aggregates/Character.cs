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

    public AuthToken AuthToken { get; set; }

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
        AuthToken.IssuedAt = issuedAt;
        AuthToken.ExpiresAt = expiresAt;
        AuthToken.AccessToken = accessToken;
        AuthToken.RefreshToken = refreshToken;
    }
}

[Table("user")]
public class AuthToken : Entity<int>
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
    public Guid CharacterId { get; set; }
    public Character Character { get; set; }
}
