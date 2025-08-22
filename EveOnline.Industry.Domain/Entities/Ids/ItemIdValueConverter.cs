using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class ItemIdValueConverter : ValueConverter<ItemId, long>
{
    public ItemIdValueConverter()
        : base(
            v => v.Value,
            v => new ItemId(v))
    {
    }
}