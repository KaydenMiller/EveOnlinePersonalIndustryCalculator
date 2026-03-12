namespace EveOnline.Industry.Domain.Specifications;

/// <summary>
/// Combines multiple specifications with AND logic — all must be satisfied.
/// </summary>
public sealed class AndSpecification<T> : ISpecification<T>
{
    private readonly IReadOnlyList<ISpecification<T>> _specifications;

    public AndSpecification(IReadOnlyList<ISpecification<T>> specifications)
    {
        _specifications = specifications;
    }

    public AndSpecification(params ISpecification<T>[] specifications)
    {
        _specifications = specifications;
    }

    public bool IsSatisfiedBy(T item)
    {
        foreach (var spec in _specifications)
        {
            if (!spec.IsSatisfiedBy(item))
                return false;
        }
        return true;
    }
}

/// <summary>
/// Combines multiple specifications with OR logic — at least one must be satisfied.
/// </summary>
public sealed class OrSpecification<T> : ISpecification<T>
{
    private readonly IReadOnlyList<ISpecification<T>> _specifications;

    public OrSpecification(IReadOnlyList<ISpecification<T>> specifications)
    {
        _specifications = specifications;
    }

    public OrSpecification(params ISpecification<T>[] specifications)
    {
        _specifications = specifications;
    }

    public bool IsSatisfiedBy(T item)
    {
        foreach (var spec in _specifications)
        {
            if (spec.IsSatisfiedBy(item))
                return true;
        }
        return false;
    }
}
