using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class WalletJournalIdValueConverter : ValueConverter<WalletJournalId, long>
{
    public WalletJournalIdValueConverter()
        : base(
            v => v.Value,
            v => new WalletJournalId(v))
    {
    }
}