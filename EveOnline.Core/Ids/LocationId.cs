using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class LocationIdConverter : JsonConverter<LocationId>
{
    public override LocationId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new LocationId(reader.GetInt64());
        return LocationId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, LocationId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(LocationIdConverter))]
public readonly record struct LocationId(long Value) : IParsable<LocationId>
{
    public static LocationId Empty => new(0);

    public static implicit operator long(LocationId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator LocationId(long value)
    {
        Validate(value);
        return new LocationId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(LocationId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static LocationId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new LocationId(id);
        }

        throw new FormatException($"Invalid {nameof(LocationId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out LocationId result)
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