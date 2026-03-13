using System.Threading;
using System.Threading.Tasks;
using EveOnline.Core.Ids;

namespace EveOnline.Industry.Authentication;

public interface ITokenProvider
{
    Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default);
    void ClearCache();
    void SetActiveCharacter(CharacterId characterId);
    void ResetActiveCharacter();
    CharacterId? ActiveCharacterId { get; }
}
