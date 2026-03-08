using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class CorporationIdConverter : JsonConverter<CorporationId>
{
    public override CorporationId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new CorporationId(reader.GetInt64());
        return CorporationId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, CorporationId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(CorporationIdConverter))]
public readonly record struct CorporationId(long Value) : IParsable<CorporationId>
{
    public static CorporationId Empty => new(0);

    public static implicit operator long(CorporationId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator CorporationId(long value)
    {
        Validate(value);
        return new CorporationId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(CorporationId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static CorporationId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new CorporationId(id);
        }

        throw new FormatException($"Invalid {nameof(CorporationId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out CorporationId result)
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