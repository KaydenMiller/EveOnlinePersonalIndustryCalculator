using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class RegionIdConverter : JsonConverter<RegionId>
{
    public override RegionId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new RegionId(reader.GetInt64());
        return RegionId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, RegionId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(RegionIdConverter))]
public readonly record struct RegionId(long Value) : IParsable<RegionId>
{
    // https://developers.eveonline.com/docs/guides/id-ranges/
    private const long MinIdValue = 10_000_000;
    private const long MaxIdValue = 19_999_999;
    
    public static RegionId Empty => new(0);

    public static implicit operator long(RegionId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator RegionId(long value)
    {
        Validate(value);
        return new RegionId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(RegionId)} value must be >= 1.");
        if (value is < MinIdValue or > MaxIdValue)
            throw new FormatException($"Invalid {nameof(RegionId)} value must be between {MinIdValue} and {MaxIdValue}");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static RegionId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new RegionId(id);
        }

        throw new FormatException($"Invalid {nameof(RegionId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out RegionId result)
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