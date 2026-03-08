namespace EveOnline.Core.Ids;

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

public class CategoryIdConverter : JsonConverter<CategoryId>
{
    public override CategoryId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new CategoryId(reader.GetInt64());
        return CategoryId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, CategoryId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

/// <summary>
/// Collection of related Groups
/// Usually differentiates the "kind" of object; E.g. "Ship" and "Module" are different Categories
/// Found in the SDE in fsd/categories.yaml, through ESI under /universe/categories/
/// </summary>
[JsonConverter(typeof(CategoryIdConverter))]
public readonly record struct CategoryId(long Value) : IParsable<CategoryId>
{
    public static CategoryId Empty => new(0);

    public static implicit operator long(CategoryId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator CategoryId(long value)
    {
        Validate(value);
        return new CategoryId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(CategoryId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static CategoryId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new CategoryId(id);
        }

        throw new FormatException($"Invalid {nameof(CategoryId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out CategoryId result)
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