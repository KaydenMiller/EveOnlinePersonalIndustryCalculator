using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class ConstellationIdConverter : JsonConverter<ConstellationId>
{
    public override ConstellationId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new ConstellationId(reader.GetInt64());
        return ConstellationId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, ConstellationId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(ConstellationIdConverter))]
public readonly record struct ConstellationId(long Value) : IParsable<ConstellationId>
{
    // https://developers.eveonline.com/docs/guides/id-ranges/
    private const long MinIdValue = 20_000_000;
    private const long MaxIdValue = 29_999_999;
    
    public static ConstellationId Empty => new(0);

    public static implicit operator long(ConstellationId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator ConstellationId(long value)
    {
        Validate(value);
        return new ConstellationId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(ConstellationId)} value must be >= 1.");
        if (value is < MinIdValue or > MaxIdValue)
            throw new FormatException($"Invalid {nameof(ConstellationId)} value must be between {MinIdValue} and {MaxIdValue}");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static ConstellationId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new ConstellationId(id);
        }

        throw new FormatException($"Invalid {nameof(ConstellationId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ConstellationId result)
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