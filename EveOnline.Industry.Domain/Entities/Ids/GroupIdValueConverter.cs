using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class GroupIdValueConverter : ValueConverter<GroupId, long>
{
    public GroupIdValueConverter()
        : base(
            v => v.Value,
            v => new GroupId(v))
    {
    }
}