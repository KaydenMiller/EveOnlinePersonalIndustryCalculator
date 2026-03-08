using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Core.Ids;

public class WalletJournalIdConverter : JsonConverter<WalletJournalId>
{
    public override WalletJournalId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new WalletJournalId(reader.GetInt64());
        return WalletJournalId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, WalletJournalId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(WalletJournalIdConverter))]
public readonly record struct WalletJournalId(long Value) : IParsable<WalletJournalId>
{
    public static WalletJournalId Empty => new(0);

    public static implicit operator long(WalletJournalId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator WalletJournalId(long value)
    {
        Validate(value);
        return new WalletJournalId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(WalletJournalId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:D}";
    }

    public static WalletJournalId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new WalletJournalId(id);
        }

        throw new FormatException($"Invalid {nameof(WalletJournalId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out WalletJournalId result)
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