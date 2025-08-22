using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveOnline.Esi.Core.Ids;

public class WalletJournalContextIdConverter : JsonConverter<WalletJournalContextId>
{
    public override WalletJournalContextId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return WalletJournalContextId.Parse(reader.GetString()!, null);
    }

    public override void Write(Utf8JsonWriter writer, WalletJournalContextId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

[JsonConverter(typeof(WalletJournalContextIdConverter))]
public readonly record struct WalletJournalContextId(long Value) : IParsable<WalletJournalContextId>
{
    public static WalletJournalContextId Empty => new(0);

    public static implicit operator long(WalletJournalContextId employeeId)
    {
        return employeeId.Value;
    }

    public static explicit operator WalletJournalContextId(long value)
    {
        Validate(value);
        return new WalletJournalContextId(value);
    }

    private static void Validate(long value)
    {
        if (value < 1)
            throw new FormatException($"Invalid {nameof(WalletJournalContextId)} value must be >= 1.");
    }

    public override string ToString()
    {
        return $"{Value:N}";
    }

    public static WalletJournalContextId Parse(string s, IFormatProvider? provider)
    {
        if (long.TryParse(s, out var id))
        {
            Validate(id);
            return new WalletJournalContextId(id);
        }

        throw new FormatException($"Invalid {nameof(WalletJournalContextId)}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out WalletJournalContextId result)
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