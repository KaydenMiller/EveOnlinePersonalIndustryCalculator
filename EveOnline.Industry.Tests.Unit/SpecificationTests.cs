using EveOnline.Industry.Domain.Specifications;

namespace EveOnline.Industry.Tests.Unit;

// Simple test record for specification tests
file record TestItem(long TypeId, double? Price, long Volume);

public class PriceRangeSpecificationTests
{
    [Test]
    public async Task PriceInRange_IsSatisfied()
    {
        var spec = new PriceRangeSpecification<TestItem>(x => x.Price, min: 100, max: 500);
        await Assert.That(spec.IsSatisfiedBy(new TestItem(1, 250, 0))).IsTrue();
    }

    [Test]
    public async Task PriceBelowMin_IsNotSatisfied()
    {
        var spec = new PriceRangeSpecification<TestItem>(x => x.Price, min: 100, max: 500);
        await Assert.That(spec.IsSatisfiedBy(new TestItem(1, 50, 0))).IsFalse();
    }

    [Test]
    public async Task PriceAboveMax_IsNotSatisfied()
    {
        var spec = new PriceRangeSpecification<TestItem>(x => x.Price, min: 100, max: 500);
        await Assert.That(spec.IsSatisfiedBy(new TestItem(1, 600, 0))).IsFalse();
    }

    [Test]
    public async Task NullPrice_WithMinSet_IsNotSatisfied()
    {
        var spec = new PriceRangeSpecification<TestItem>(x => x.Price, min: 100, max: null);
        await Assert.That(spec.IsSatisfiedBy(new TestItem(1, null, 0))).IsFalse();
    }

    [Test]
    public async Task NullPrice_WithNoFilters_IsSatisfied()
    {
        var spec = new PriceRangeSpecification<TestItem>(x => x.Price, min: null, max: null);
        await Assert.That(spec.IsSatisfiedBy(new TestItem(1, null, 0))).IsTrue();
    }

    [Test]
    public async Task HasFilter_WithMin_ReturnsTrue()
    {
        var spec = new PriceRangeSpecification<TestItem>(x => x.Price, min: 100, max: null);
        await Assert.That(spec.HasFilter).IsTrue();
    }

    [Test]
    public async Task HasFilter_NoBounds_ReturnsFalse()
    {
        var spec = new PriceRangeSpecification<TestItem>(x => x.Price, min: null, max: null);
        await Assert.That(spec.HasFilter).IsFalse();
    }
}

public class VolumeRangeSpecificationTests
{
    [Test]
    public async Task VolumeInRange_IsSatisfied()
    {
        var spec = new VolumeRangeSpecification<TestItem>(x => x.Volume, min: 10, max: 100);
        await Assert.That(spec.IsSatisfiedBy(new TestItem(1, null, 50))).IsTrue();
    }

    [Test]
    public async Task VolumeBelowMin_IsNotSatisfied()
    {
        var spec = new VolumeRangeSpecification<TestItem>(x => x.Volume, min: 10, max: 100);
        await Assert.That(spec.IsSatisfiedBy(new TestItem(1, null, 5))).IsFalse();
    }

    [Test]
    public async Task VolumeAboveMax_IsNotSatisfied()
    {
        var spec = new VolumeRangeSpecification<TestItem>(x => x.Volume, min: 10, max: 100);
        await Assert.That(spec.IsSatisfiedBy(new TestItem(1, null, 200))).IsFalse();
    }
}

public class ExcludedTypesSpecificationTests
{
    [Test]
    public async Task TypeNotExcluded_IsSatisfied()
    {
        var excluded = new HashSet<long> { 100, 200 };
        var spec = new ExcludedTypesSpecification<TestItem>(x => x.TypeId, excluded);
        await Assert.That(spec.IsSatisfiedBy(new TestItem(50, null, 0))).IsTrue();
    }

    [Test]
    public async Task TypeExcluded_IsNotSatisfied()
    {
        var excluded = new HashSet<long> { 100, 200 };
        var spec = new ExcludedTypesSpecification<TestItem>(x => x.TypeId, excluded);
        await Assert.That(spec.IsSatisfiedBy(new TestItem(100, null, 0))).IsFalse();
    }

    [Test]
    public async Task EmptyExclusionSet_AllSatisfied()
    {
        var excluded = new HashSet<long>();
        var spec = new ExcludedTypesSpecification<TestItem>(x => x.TypeId, excluded);
        await Assert.That(spec.IsSatisfiedBy(new TestItem(100, null, 0))).IsTrue();
    }
}

public class CompositeSpecificationTests
{
    [Test]
    public async Task AndSpecification_AllSatisfied_ReturnsTrue()
    {
        var specs = new ISpecification<TestItem>[]
        {
            new PriceRangeSpecification<TestItem>(x => x.Price, min: 100, max: null),
            new VolumeRangeSpecification<TestItem>(x => x.Volume, min: 10, max: null)
        };
        var and = new AndSpecification<TestItem>(specs);
        await Assert.That(and.IsSatisfiedBy(new TestItem(1, 200, 50))).IsTrue();
    }

    [Test]
    public async Task AndSpecification_OneFails_ReturnsFalse()
    {
        var specs = new ISpecification<TestItem>[]
        {
            new PriceRangeSpecification<TestItem>(x => x.Price, min: 100, max: null),
            new VolumeRangeSpecification<TestItem>(x => x.Volume, min: 10, max: null)
        };
        var and = new AndSpecification<TestItem>(specs);
        await Assert.That(and.IsSatisfiedBy(new TestItem(1, 200, 5))).IsFalse();
    }

    [Test]
    public async Task OrSpecification_OneSatisfied_ReturnsTrue()
    {
        var specs = new ISpecification<TestItem>[]
        {
            new PriceRangeSpecification<TestItem>(x => x.Price, min: 1000, max: null),
            new VolumeRangeSpecification<TestItem>(x => x.Volume, min: 10, max: null)
        };
        var or = new OrSpecification<TestItem>(specs);
        // Price fails (50 < 1000) but volume passes (50 >= 10)
        await Assert.That(or.IsSatisfiedBy(new TestItem(1, 50, 50))).IsTrue();
    }

    [Test]
    public async Task OrSpecification_NoneSatisfied_ReturnsFalse()
    {
        var specs = new ISpecification<TestItem>[]
        {
            new PriceRangeSpecification<TestItem>(x => x.Price, min: 1000, max: null),
            new VolumeRangeSpecification<TestItem>(x => x.Volume, min: 100, max: null)
        };
        var or = new OrSpecification<TestItem>(specs);
        await Assert.That(or.IsSatisfiedBy(new TestItem(1, 50, 5))).IsFalse();
    }
}
