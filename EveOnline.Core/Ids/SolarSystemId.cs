using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class SolarSystemIdConverter : JsonConverter<SolarSystemId>
{
    public override SolarSystemId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new SolarSystemId(reader.GetInt64());
        return SolarSystemId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, SolarSystemId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(SolarSystemIdConverter))]
public readonly record struct SolarSystemId(long Value) : IParsable<SolarSystemId>
{
    // https://developers.eveonline.com/docs/guides/id-ranges/
    private const long MinIdValue = 30_000_000;
    private const long MaxIdValue = 39_999_999;
    
    public static SolarSystemId Empty => new(0);

    public static implicit operator long(SolarSystemId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator SolarSystemId(long value)
    {
        Validate(value);
        return new SolarSystemId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(SolarSystemId)} value must be >= 1.");
        if (value is < MinIdValue or > MaxIdValue)
            throw new FormatException($"Invalid {nameof(SolarSystemId)} value must be between {MinIdValue} and {MaxIdValue}");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static SolarSystemId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new SolarSystemId(id);
        }

        throw new FormatException($"Invalid {nameof(SolarSystemId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out SolarSystemId result)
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