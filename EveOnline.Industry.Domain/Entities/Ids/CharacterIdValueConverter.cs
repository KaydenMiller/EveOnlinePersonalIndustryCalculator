using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class CharacterIdValueConverter : ValueConverter<CharacterId, long>
{
    public CharacterIdValueConverter()
        : base(
            v => v.Value,
            v => new CharacterId(v))
    {
    }
}