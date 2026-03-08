using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class TypeIdConverter : JsonConverter<TypeId>
{
    public override TypeId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new TypeId(reader.GetInt64());
        return TypeId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, TypeId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

/// <summary>
/// Game object. Types describe most "things" in the game; cargo items, ships, objects in space
/// Found in the SDE in fsd/types.yaml, through ESI under /universe/types/
/// </summary>
[JsonConverter(typeof(TypeIdConverter))]
public readonly record struct TypeId(long Value) : IParsable<TypeId>
{
    public static TypeId Empty => new(0);

    public static implicit operator long(TypeId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator TypeId(long value)
    {
        Validate(value);
        return new TypeId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(TypeId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static TypeId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new TypeId(id);
        }

        throw new FormatException($"Invalid {nameof(TypeId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out TypeId result)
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