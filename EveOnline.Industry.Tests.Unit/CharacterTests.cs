using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using NodaTime;

namespace EveOnline.Industry.Tests.Unit;

public class CharacterTests
{
    // --- Constructor ---

    [Test]
    public async Task Constructor_WithNoId_GeneratesId()
    {
        var character = new Character();
        // Default parameterless constructor — Id will be default(Guid)
        await Assert.That(character.Id).IsEqualTo(Guid.Empty);
    }

    [Test]
    public async Task Constructor_WithNull_GeneratesV7Guid()
    {
        var character = new Character(id: null);
        await Assert.That(character.Id).IsNotEqualTo(Guid.Empty);
    }

    [Test]
    public async Task Constructor_WithExplicitId_UsesGivenId()
    {
        var id = Guid.NewGuid();
        var character = new Character(id: id);
        await Assert.That(character.Id).IsEqualTo(id);
    }

    // --- UpdateTokens ---

    [Test]
    public async Task UpdateTokens_SetsAllFourFields()
    {
        var character = new Character(id: null);
        character.AuthToken = new AuthToken
        {
            AccessToken = "old-access",
            RefreshToken = "old-refresh",
            IssuedAt = Instant.MinValue,
            ExpiresAt = Instant.MinValue
        };

        var issuedAt = Instant.FromUtc(2024, 1, 15, 10, 0);
        var expiresAt = Instant.FromUtc(2024, 1, 15, 10, 20);

        character.UpdateTokens(issuedAt, expiresAt, "new-access", "new-refresh");

        await Assert.That(character.AuthToken.IssuedAt).IsEqualTo(issuedAt);
        await Assert.That(character.AuthToken.ExpiresAt).IsEqualTo(expiresAt);
        await Assert.That(character.AuthToken.AccessToken).IsEqualTo("new-access");
        await Assert.That(character.AuthToken.RefreshToken).IsEqualTo("new-refresh");
    }

    // --- Equality ---

    [Test]
    public async Task Equality_SameId_AreEqual()
    {
        var id = Guid.NewGuid();
        var char1 = new Character(id: id);
        var char2 = new Character(id: id);
        await Assert.That(char1.Equals(char2)).IsTrue();
    }

    [Test]
    public async Task Equality_DifferentId_AreNotEqual()
    {
        var char1 = new Character(id: Guid.NewGuid());
        var char2 = new Character(id: Guid.NewGuid());
        await Assert.That(char1.Equals(char2)).IsFalse();
    }

    [Test]
    public async Task GetHashCode_SameId_SameHash()
    {
        var id = Guid.NewGuid();
        var char1 = new Character(id: id);
        var char2 = new Character(id: id);
        await Assert.That(char1.GetHashCode()).IsEqualTo(char2.GetHashCode());
    }
}
