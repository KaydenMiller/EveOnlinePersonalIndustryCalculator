using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;


public class MetaGroupIdConverter : JsonConverter<MetaGroupId>
{
    public override MetaGroupId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new MetaGroupId(reader.GetInt64());
        return MetaGroupId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, MetaGroupId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

/// <summary>
/// Tech-tier such as T1/T2/T3/Faction
/// Not to be confused with regular item Group or MarketGroup
/// Found in the SDE in fsd/metaGroups.yaml, not available through ESI
/// </summary>
[JsonConverter(typeof(MetaGroupIdConverter))]
public readonly record struct MetaGroupId(long Value) : IParsable<MetaGroupId>
{
    public static MetaGroupId Empty => new(0);

    public static implicit operator long(MetaGroupId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator MetaGroupId(long value)
    {
        Validate(value);
        return new MetaGroupId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(MetaGroupId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static MetaGroupId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new MetaGroupId(id);
        }

        throw new FormatException($"Invalid {nameof(MetaGroupId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out MetaGroupId result)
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