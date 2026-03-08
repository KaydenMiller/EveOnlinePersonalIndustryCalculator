namespace EveOnline.Industry.Authentication;

public class EveOnlineAuthOptions
{
    public string ClientId { get; set; } = string.Empty;
    public string CallbackUrl { get; set; } = "http://localhost:6789/epic/authorization/callback";
    public string[] Scopes { get; set; } = [];
}
