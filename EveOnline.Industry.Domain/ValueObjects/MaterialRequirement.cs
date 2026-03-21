using System;

namespace EveOnline.Industry.Domain.ValueObjects;

public record MaterialRequirement(int TypeId, string TypeName, long QuantityRequired, long QuantityOnHand)
{
    public long Deficit => Math.Max(0, QuantityRequired - QuantityOnHand);
    public bool IsSatisfied => QuantityOnHand >= QuantityRequired;
    public double FulfillmentPercent => QuantityRequired > 0
        ? Math.Min(100.0, (double)QuantityOnHand / QuantityRequired * 100.0)
        : 100.0;
}
