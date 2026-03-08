using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class StructureIdConverter : JsonConverter<StructureId>
{
    public override StructureId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new StructureId(reader.GetInt64());
        return StructureId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, StructureId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(StructureIdConverter))]
public readonly record struct StructureId(long Value) : IParsable<StructureId>
{
    public static StructureId Empty => new(0);

    public static implicit operator long(StructureId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator StructureId(long value)
    {
        Validate(value);
        return new StructureId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(StructureId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static StructureId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new StructureId(id);
        }

        throw new FormatException($"Invalid {nameof(StructureId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out StructureId result)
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