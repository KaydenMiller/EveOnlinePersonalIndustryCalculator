using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class CorporationIdValueConverter : ValueConverter<WalletJournalId, long>
{
    public CorporationIdValueConverter()
        : base(
            v => v.Value,
            v => new WalletJournalId(v))
    {
    }
}