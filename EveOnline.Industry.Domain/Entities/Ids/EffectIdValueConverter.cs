using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class EffectIdValueConverter : ValueConverter<EffectId, long>
{
    public EffectIdValueConverter()
        : base(
            v => v.Value,
            v => new EffectId(v))
    {
    }
}