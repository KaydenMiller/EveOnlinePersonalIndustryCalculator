namespace EveOnline.Industry.Domain.Specifications;

/// <summary>
/// Excludes items whose type ID is in the excluded set.
/// </summary>
public sealed class ExcludedTypesSpecification<T> : ISpecification<T>
{
    private readonly Func<T, long> _typeIdAccessor;
    private readonly IReadOnlySet<long> _excludedTypeIds;

    public ExcludedTypesSpecification(Func<T, long> typeIdAccessor, IReadOnlySet<long> excludedTypeIds)
    {
        _typeIdAccessor = typeIdAccessor;
        _excludedTypeIds = excludedTypeIds;
    }

    public bool IsSatisfiedBy(T item)
    {
        return !_excludedTypeIds.Contains(_typeIdAccessor(item));
    }

    public bool HasFilter => _excludedTypeIds.Count > 0;
}
