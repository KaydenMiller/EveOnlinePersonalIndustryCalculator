using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class AttributeIdValueConverter : ValueConverter<AttributeId, long>
{
    public AttributeIdValueConverter()
        : base(
            v => v.Value,
            v => new AttributeId(v))
    {
    }
}