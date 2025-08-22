using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class TypeIdValueConverter : ValueConverter<TypeId, long>
{
    public TypeIdValueConverter()
        : base(
            v => v.Value,
            v => new TypeId(v))
    {
    }
}