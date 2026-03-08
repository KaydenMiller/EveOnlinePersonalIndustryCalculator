using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class FacilityIdConverter : JsonConverter<FacilityId>
{
    public override FacilityId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new FacilityId(reader.GetInt64());
        return FacilityId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, FacilityId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(FacilityIdConverter))]
public readonly record struct FacilityId(long Value) : IParsable<FacilityId>
{
    public static FacilityId Empty => new(0);

    public static implicit operator long(FacilityId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator FacilityId(long value)
    {
        Validate(value);
        return new FacilityId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(FacilityId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static FacilityId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new FacilityId(id);
        }

        throw new FormatException($"Invalid {nameof(FacilityId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out FacilityId result)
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