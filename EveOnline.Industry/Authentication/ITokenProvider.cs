using System.Threading;
using System.Threading.Tasks;

namespace EveOnline.Industry.Authentication;

public interface ITokenProvider
{
    Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default);
    void ClearCache();
}
