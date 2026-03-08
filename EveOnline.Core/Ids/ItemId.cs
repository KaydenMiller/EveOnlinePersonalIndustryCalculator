using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class ItemIdConverter : JsonConverter<ItemId>
{
    public override ItemId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new ItemId(reader.GetInt64());
        return ItemId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, ItemId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

/// <summary>
/// An individual instance of a type; e.g., Type 648 ("Badger") describes all Badger ships, any individual assembled ship has a unique itemID.
/// An "instance" as opposed to a "class" in programming terms
/// </summary>
[JsonConverter(typeof(ItemIdConverter))]
public readonly record struct ItemId(long Value) : IParsable<ItemId>
{
    public static ItemId Empty => new(0);

    public static implicit operator long(ItemId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator ItemId(long value)
    {
        Validate(value);
        return new ItemId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(ItemId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static ItemId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new ItemId(id);
        }

        throw new FormatException($"Invalid {nameof(ItemId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ItemId result)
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