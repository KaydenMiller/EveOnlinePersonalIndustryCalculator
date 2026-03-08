using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class OwnerIdConverter : JsonConverter<OwnerId>
{
    public override OwnerId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new OwnerId(reader.GetInt64());
        return OwnerId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, OwnerId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(OwnerIdConverter))]
public readonly record struct OwnerId(long Value) : IParsable<OwnerId>
{
    public static OwnerId Empty => new(0);

    public static implicit operator long(OwnerId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator OwnerId(long value)
    {
        Validate(value);
        return new OwnerId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(OwnerId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static OwnerId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new OwnerId(id);
        }

        throw new FormatException($"Invalid {nameof(OwnerId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out OwnerId result)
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