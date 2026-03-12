namespace EveOnline.Industry.Domain.Specifications;

/// <summary>
/// Specification pattern interface for encapsulating domain filter logic.
/// </summary>
public interface ISpecification<in T>
{
    bool IsSatisfiedBy(T item);
}
