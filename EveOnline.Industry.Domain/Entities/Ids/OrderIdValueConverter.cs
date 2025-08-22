using EveOnline.Esi.Core.Ids;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EveOnline.Industry.Domain.Entities.Ids;

public class OrderIdValueConverter : ValueConverter<OrderId, long>
{
    public OrderIdValueConverter()
        : base(
            v => v.Value,
            v => new OrderId(v))
    {
    }
}