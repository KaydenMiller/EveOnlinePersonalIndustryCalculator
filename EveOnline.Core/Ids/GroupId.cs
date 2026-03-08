using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class GroupIdConverter : JsonConverter<GroupId>
{
    public override GroupId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new GroupId(reader.GetInt64());
        return GroupId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, GroupId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

/// <summary>
/// Collection of related Types
/// Not to be confused with MetaGroup or MarketGroup
///  Found in the SDE in fsd/groups.yaml, through ESI under /universe/groups/
/// </summary>
[JsonConverter(typeof(GroupIdConverter))]
public readonly record struct GroupId(long Value) : IParsable<GroupId>
{
    public static GroupId Empty => new(0);

    public static implicit operator long(GroupId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator GroupId(long value)
    {
        Validate(value);
        return new GroupId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(GroupId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static GroupId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new GroupId(id);
        }

        throw new FormatException($"Invalid {nameof(GroupId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out GroupId result)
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