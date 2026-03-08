using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;


public class AttributeIdConverter : JsonConverter<AttributeId>
{
    public override AttributeId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new AttributeId(reader.GetInt64());
        return AttributeId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, AttributeId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

/// <summary>
/// (Additional) properties of a Type, such as HP, maximum velocity, and other item stats
/// Found in the SDE in fsd/dogmaAttributes.yaml, through ESI under /dogma/attributes/
/// </summary>
[JsonConverter(typeof(AttributeIdConverter))]
public readonly record struct AttributeId(long Value) : IParsable<AttributeId>
{
    public static AttributeId Empty => new(0);

    public static implicit operator long(AttributeId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator AttributeId(long value)
    {
        Validate(value);
        return new AttributeId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(AttributeId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static AttributeId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new AttributeId(id);
        }

        throw new FormatException($"Invalid {nameof(AttributeId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out AttributeId result)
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