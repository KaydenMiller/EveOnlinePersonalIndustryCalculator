using System;

namespace EveOnline.Industry.Domain.ValueObjects;

/// <summary>
/// Represents a volume in cubic meters (m³).
/// </summary>
public readonly record struct Volume(double Value) : IComparable<Volume>
{
    public static Volume Zero => new(0);

    public static Volume operator +(Volume a, Volume b) => new(a.Value + b.Value);
    public static Volume operator -(Volume a, Volume b) => new(a.Value - b.Value);
    public static Volume operator *(Volume a, double factor) => new(a.Value * factor);
    public static Volume operator *(double factor, Volume a) => new(a.Value * factor);
    public static Volume operator /(Volume a, double divisor) => new(a.Value / divisor);

    public static bool operator >(Volume a, Volume b) => a.Value > b.Value;
    public static bool operator <(Volume a, Volume b) => a.Value < b.Value;
    public static bool operator >=(Volume a, Volume b) => a.Value >= b.Value;
    public static bool operator <=(Volume a, Volume b) => a.Value <= b.Value;

    public int CompareTo(Volume other) => Value.CompareTo(other.Value);

    public override string ToString() => $"{Value:N1} m³";
}
