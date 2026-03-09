using EveOnline.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class StructureIdValueConverter : ValueConverter<StructureId, long>
{
    public StructureIdValueConverter()
        : base(
            v => v.Value,
            v => new StructureId(v))
    {
    }
}
