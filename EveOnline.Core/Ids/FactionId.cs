using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class FactionIdConverter : JsonConverter<FactionId>
{
    public override FactionId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new FactionId(reader.GetInt64());
        return FactionId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, FactionId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(FactionIdConverter))]
public readonly record struct FactionId(long Value) : IParsable<FactionId>
{
    public static FactionId Empty => new(0);

    public static implicit operator long(FactionId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator FactionId(long value)
    {
        Validate(value);
        return new FactionId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(FactionId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static FactionId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new FactionId(id);
        }

        throw new FormatException($"Invalid {nameof(FactionId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out FactionId result)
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