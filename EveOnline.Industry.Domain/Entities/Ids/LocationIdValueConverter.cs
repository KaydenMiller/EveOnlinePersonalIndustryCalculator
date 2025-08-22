using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class LocationIdValueConverter : ValueConverter<LocationId, long>
{
    public LocationIdValueConverter()
        : base(
            v => v.Value,
            v => new LocationId(v))
    {
    }
}