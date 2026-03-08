using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class EffectIdConverter : JsonConverter<EffectId>
{
    public override EffectId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new EffectId(reader.GetInt64());
        return EffectId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, EffectId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

/// <summary>
/// Game logic element. Describes interactions between attributes
/// Some properties are also stored as effects rather than attributes (E.g. which slot a module uses)
/// Found in the SDE in fsd/dogmaEffects.yaml, through ESI under /dogma/effects/
/// </summary>
[JsonConverter(typeof(EffectIdConverter))]
public readonly record struct EffectId(long Value) : IParsable<EffectId>
{
    public static EffectId Empty => new(0);

    public static implicit operator long(EffectId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator EffectId(long value)
    {
        Validate(value);
        return new EffectId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(EffectId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static EffectId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new EffectId(id);
        }

        throw new FormatException($"Invalid {nameof(EffectId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out EffectId result)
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