using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Esi.Core.Ids;

public class RegionIdConverter : JsonConverter<RegionId>
{
    public override RegionId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return RegionId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, RegionId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(RegionIdConverter))]
public readonly record struct RegionId(long Value) : IParsable<RegionId>
{
    public static RegionId Empty => new(0);

    public static implicit operator long(RegionId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator RegionId(long value)
    {
        Validate(value);
        return new RegionId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(RegionId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:N}";
    }

    public static RegionId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new RegionId(id);
        }

        throw new FormatException($"Invalid {nameof(RegionId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out RegionId result)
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