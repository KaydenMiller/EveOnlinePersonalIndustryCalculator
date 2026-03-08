using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EveOnline.Core.Ids;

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
        if (tokenParts.Length < 3)
            throw new TokenParsingException("Invalid JWT token format: expected 3 parts separated by '.'");

        var body = tokenParts[1];

        byte[] jsonBytes;
        try
        {
            // Convert Base64URL to standard Base64
            var base64 = body.Replace('-', '+').Replace('_', '/');
            // Add padding
            switch (base64.Length % 4)
            {
                case 2: base64 += "=="; break;
                case 3: base64 += "="; break;
            }
            jsonBytes = Convert.FromBase64String(base64);
        }
        catch (FormatException ex)
        {
            throw new TokenParsingException("Failed to decode JWT payload from Base64", ex);
        }

        var json = Encoding.UTF8.GetString(jsonBytes);

        var data = JsonSerializer.Deserialize<TokenData>(json);

        if (data is null)
            throw new TokenParsingException("Failed to deserialize JWT payload into TokenData");

        return data;
    }
}
