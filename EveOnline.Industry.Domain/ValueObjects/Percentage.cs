using System;

namespace EveOnline.Industry.Domain.ValueObjects;

/// <summary>
/// Represents a percentage value stored as 0-100 (e.g., 3.5 means 3.5%).
/// </summary>
public readonly record struct Percentage(double Value) : IComparable<Percentage>
{
    public static Percentage Zero => new(0);

    /// <summary>Returns the percentage as a decimal (e.g., 3.5% → 0.035).</summary>
    public double AsDecimal() => Value / 100.0;

    public static bool operator >(Percentage a, Percentage b) => a.Value > b.Value;
    public static bool operator <(Percentage a, Percentage b) => a.Value < b.Value;
    public static bool operator >=(Percentage a, Percentage b) => a.Value >= b.Value;
    public static bool operator <=(Percentage a, Percentage b) => a.Value <= b.Value;

    public int CompareTo(Percentage other) => Value.CompareTo(other.Value);

    public override string ToString() => $"{Value:N1}%";
}
