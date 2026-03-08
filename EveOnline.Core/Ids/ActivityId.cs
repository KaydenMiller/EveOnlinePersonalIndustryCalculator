using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class ActivityIdConverter : JsonConverter<ActivityId>
{
    public override ActivityId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new ActivityId(reader.GetInt64());
        return ActivityId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, ActivityId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(ActivityIdConverter))]
public readonly record struct ActivityId(long Value) : IParsable<ActivityId>
{
    public static ActivityId Empty => new(0);

    public static implicit operator long(ActivityId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator ActivityId(long value)
    {
        Validate(value);
        return new ActivityId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(ActivityId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static ActivityId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new ActivityId(id);
        }

        throw new FormatException($"Invalid {nameof(ActivityId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ActivityId result)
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