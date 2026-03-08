using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class MarketGroupIdConverter : JsonConverter<MarketGroupId>
{
    public override MarketGroupId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new MarketGroupId(reader.GetInt64());
        return MarketGroupId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, MarketGroupId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

/// <summary>
/// A single tab (or tab group) in the market
/// Not to be confused with regular item Group or MetaGroup
/// Found in the SDE in fsd/marketGroups.yaml, through ESI under /markets/groups/
/// </summary>
[JsonConverter(typeof(MarketGroupIdConverter))]
public readonly record struct MarketGroupId(long Value) : IParsable<MarketGroupId>
{
    public static MarketGroupId Empty => new(0);

    public static implicit operator long(MarketGroupId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator MarketGroupId(long value)
    {
        Validate(value);
        return new MarketGroupId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(MarketGroupId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static MarketGroupId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new MarketGroupId(id);
        }

        throw new FormatException($"Invalid {nameof(MarketGroupId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out MarketGroupId result)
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