using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class IconIdConverter : JsonConverter<IconId>
{
    public override IconId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new IconId(reader.GetInt64());
        return IconId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, IconId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

/// <summary>
/// Icon images, such as inventory icons, UI icons, overview icons, etc.
/// Found in the SDE in fsd/iconIDs.yaml, not available through ESI
/// </summary>
[JsonConverter(typeof(IconIdConverter))]
public readonly record struct IconId(long Value) : IParsable<IconId>
{
    public static IconId Empty => new(0);

    public static implicit operator long(IconId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator IconId(long value)
    {
        Validate(value);
        return new IconId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(IconId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static IconId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new IconId(id);
        }

        throw new FormatException($"Invalid {nameof(IconId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out IconId result)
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