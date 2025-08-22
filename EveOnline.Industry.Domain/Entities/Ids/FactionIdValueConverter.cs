using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class FactionIdValueConverter : ValueConverter<FactionId, long>
{
    public FactionIdValueConverter()
        : base(
            v => v.Value,
            v => new FactionId(v))
    {
    }
}