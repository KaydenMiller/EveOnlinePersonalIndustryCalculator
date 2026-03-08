using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class AllianceIdConverter : JsonConverter<AllianceId>
{
    public override AllianceId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new AllianceId(reader.GetInt64());
        return AllianceId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, AllianceId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(AllianceIdConverter))]
public readonly record struct AllianceId(long Value) : IParsable<AllianceId>
{
    public static AllianceId Empty => new(0);

    public static implicit operator long(AllianceId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator AllianceId(long value)
    {
        Validate(value);
        return new AllianceId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(AllianceId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static AllianceId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new AllianceId(id);
        }

        throw new FormatException($"Invalid {nameof(AllianceId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out AllianceId result)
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