using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class FacilityIdValueConverter : ValueConverter<FacilityId, long>
{
    public FacilityIdValueConverter()
        : base(
            v => v.Value,
            v => new FacilityId(v))
    {
    }
}