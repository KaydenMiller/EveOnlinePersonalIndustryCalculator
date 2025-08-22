using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EveOnline.Esi.Core.Ids;

namespace EveOnline.Industry.Authentication;

public class TokenData
{
    [JsonPropertyName("sub")]
    public string Subject { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("exp")]
    public long ExpiresAt { get; set; }
    
    [JsonPropertyName("iat")]
    public long IssuedAt { get; set; }


    private CharacterId? _characterId;
    [JsonIgnore]
    public CharacterId CharacterId
    {
        get
        {
            if (_characterId is not null)
            {
                return _characterId.Value;
            }
            
            var value = Subject.Split(':').Last();
            var characterId = new CharacterId(long.Parse(value));
            _characterId = characterId;
            return _characterId.Value;
        }
    }
}


public static class TokenParser
{
    public static TokenData Parse(string token)
    {
        var tokenParts = token.Split('.');
        var header = tokenParts[0];
        var body = tokenParts[1];
        var signature = tokenParts[2];

        byte[] jsonBytes;

        try
        {
            jsonBytes = Convert.FromBase64String(body);
        }
        catch
        {
            try
            {
                body += "=";
                jsonBytes = Convert.FromBase64String(body);
            }
            catch
            {
                body += "=";
                jsonBytes = Convert.FromBase64String(body);
            }
        }
        
        var json = Encoding.UTF8.GetString(jsonBytes);

        var data = JsonSerializer.Deserialize<TokenData>(json);

        if (data is null)
            throw new Exception("Something went wrong parsing the token");

        return data;
    }
}