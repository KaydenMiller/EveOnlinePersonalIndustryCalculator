using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class SkillIdConverter : JsonConverter<SkillId>
{
    public override SkillId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new SkillId(reader.GetInt64());
        return SkillId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, SkillId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(SkillIdConverter))]
public readonly record struct SkillId(long Value) : IParsable<SkillId>
{
    public static SkillId Empty => new(0);

    public static implicit operator long(SkillId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator SkillId(long value)
    {
        Validate(value);
        return new SkillId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(SkillId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static SkillId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new SkillId(id);
        }

        throw new FormatException($"Invalid {nameof(SkillId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out SkillId result)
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