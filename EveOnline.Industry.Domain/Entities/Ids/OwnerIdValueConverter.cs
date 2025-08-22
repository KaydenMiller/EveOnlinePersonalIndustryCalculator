using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class OwnerIdValueConverter : ValueConverter<OwnerId, long>
{
    public OwnerIdValueConverter()
        : base(
            v => v.Value,
            v => new OwnerId(v))
    {
    }
}