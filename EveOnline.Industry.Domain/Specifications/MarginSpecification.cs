namespace EveOnline.Industry.Domain.Specifications;

/// <summary>
/// Filters items by a nullable margin/percentage property within a min/max range.
/// </summary>
public sealed class MarginSpecification<T> : ISpecification<T>
{
    private readonly Func<T, double?> _marginAccessor;
    private readonly double? _min;
    private readonly double? _max;

    public MarginSpecification(Func<T, double?> marginAccessor, double? min, double? max)
    {
        _marginAccessor = marginAccessor;
        _min = min;
        _max = max;
    }

    public bool IsSatisfiedBy(T item)
    {
        var margin = _marginAccessor(item);

        if (_min.HasValue && (!margin.HasValue || margin.Value < _min.Value))
            return false;
        if (_max.HasValue && (!margin.HasValue || margin.Value > _max.Value))
            return false;

        return true;
    }

    public bool HasFilter => _min.HasValue || _max.HasValue;
}
