using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class SolarSystemIdValueConverter : ValueConverter<SolarSystemId, long>
{
    public SolarSystemIdValueConverter()
        : base(
            v => v.Value,
            v => new SolarSystemId(v))
    {
    }
}