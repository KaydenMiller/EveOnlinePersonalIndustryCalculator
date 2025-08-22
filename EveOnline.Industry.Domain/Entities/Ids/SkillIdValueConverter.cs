using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class SkillIdValueConverter : ValueConverter<SkillId, long>
{
    public SkillIdValueConverter()
        : base(
            v => v.Value,
            v => new SkillId(v))
    {
    }
}