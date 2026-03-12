using EveOnline.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class CorporationIdValueConverter : ValueConverter<CorporationId, long>
{
    public CorporationIdValueConverter()
        : base(
            v => v.Value,
            v => new CorporationId(v))
    {
    }
}
