using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class GraphicIdConverter : JsonConverter<GraphicId>
{
    public override GraphicId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new GraphicId(reader.GetInt64());
        return GraphicId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, GraphicId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

/// <summary>
/// Data about 3D models; Model geometry, textures, icons/renders of those models
/// Found in the SDE in fsd/graphicIDs.yaml, through ESI under /universe/graphics/
/// </summary>
[JsonConverter(typeof(GraphicIdConverter))]
public readonly record struct GraphicId(long Value) : IParsable<GraphicId>
{
    public static GraphicId Empty => new(0);

    public static implicit operator long(GraphicId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator GraphicId(long value)
    {
        Validate(value);
        return new GraphicId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(GraphicId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static GraphicId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new GraphicId(id);
        }

        throw new FormatException($"Invalid {nameof(GraphicId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out GraphicId result)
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