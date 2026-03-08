using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class CharacterIdConverter : JsonConverter<CharacterId>
{
    public override CharacterId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new CharacterId(reader.GetInt64());
        return CharacterId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, CharacterId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(CharacterIdConverter))]
public readonly record struct CharacterId(long Value) : IParsable<CharacterId>
{
    public static CharacterId Empty => new(0);

    public static implicit operator long(CharacterId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator CharacterId(long value)
    {
        Validate(value);
        return new CharacterId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(CharacterId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static CharacterId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new CharacterId(id);
        }

        throw new FormatException($"Invalid {nameof(CharacterId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out CharacterId result)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            result = Empty;
            return false;
        }

        try
        {
            result = Parse(s, provider);
            return true;
        }
        catch
        {
            result = Empty;
            return false;
        }
    }
}