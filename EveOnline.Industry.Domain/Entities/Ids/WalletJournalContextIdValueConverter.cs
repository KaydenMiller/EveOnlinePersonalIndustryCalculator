using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class WalletJournalContextIdValueConverter : ValueConverter<WalletJournalContextId, long>
{
    public WalletJournalContextIdValueConverter()
        : base(
            v => v.Value,
            v => new WalletJournalContextId(v))
    {
    }
}