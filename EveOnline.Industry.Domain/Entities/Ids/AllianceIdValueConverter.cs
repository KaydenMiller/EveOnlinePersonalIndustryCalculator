using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class AllianceIdValueConverter : ValueConverter<AllianceId, long>
{
    public AllianceIdValueConverter()
        : base(
            v => v.Value,
            v => new AllianceId(v))
    {
    }
}