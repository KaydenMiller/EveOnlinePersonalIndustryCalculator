using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class MarketGroupIdValueConverter : ValueConverter<MarketGroupId, long>
{
    public MarketGroupIdValueConverter()
        : base(
            v => v.Value,
            v => new MarketGroupId(v))
    {
    }
}