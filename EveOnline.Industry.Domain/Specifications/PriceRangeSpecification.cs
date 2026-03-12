namespace EveOnline.Industry.Domain.Specifications;

/// <summary>
/// Filters items by a nullable price property within a min/max range.
/// Items with null prices are excluded if any bound is set.
/// </summary>
public sealed class PriceRangeSpecification<T> : ISpecification<T>
{
    private readonly Func<T, double?> _priceAccessor;
    private readonly double? _min;
    private readonly double? _max;

    public PriceRangeSpecification(Func<T, double?> priceAccessor, double? min, double? max)
    {
        _priceAccessor = priceAccessor;
        _min = min;
        _max = max;
    }

    public bool IsSatisfiedBy(T item)
    {
        var price = _priceAccessor(item);

        if (_min.HasValue && (!price.HasValue || price.Value < _min.Value))
            return false;
        if (_max.HasValue && (!price.HasValue || price.Value > _max.Value))
            return false;

        return true;
    }

    public bool HasFilter => _min.HasValue || _max.HasValue;
}
