namespace EveOnline.Industry.Domain.Specifications;

/// <summary>
/// Filters items by a volume property within a min/max range.
/// </summary>
public sealed class VolumeRangeSpecification<T> : ISpecification<T>
{
    private readonly Func<T, long> _volumeAccessor;
    private readonly long? _min;
    private readonly long? _max;

    public VolumeRangeSpecification(Func<T, long> volumeAccessor, long? min, long? max)
    {
        _volumeAccessor = volumeAccessor;
        _min = min;
        _max = max;
    }

    public bool IsSatisfiedBy(T item)
    {
        var volume = _volumeAccessor(item);

        if (_min.HasValue && volume < _min.Value)
            return false;
        if (_max.HasValue && volume > _max.Value)
            return false;

        return true;
    }

    public bool HasFilter => _min.HasValue || _max.HasValue;
}
