using System.Text.Json.Serialization;

namespace EveOnline.Esi.Client.Endpoints.Search.Models;

public class SearchResult
{
    [JsonPropertyName("structure")]
    public List<long>? Structure { get; set; }
}
