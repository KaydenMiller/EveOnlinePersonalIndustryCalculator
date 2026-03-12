using System;

namespace EveOnline.Industry.Domain.ValueObjects;

/// <summary>
/// Represents an ISK (Interstellar Kredit) monetary value.
/// </summary>
public readonly record struct Isk(double Value) : IComparable<Isk>
{
    public static Isk Zero => new(0);

    public static Isk operator +(Isk a, Isk b) => new(a.Value + b.Value);
    public static Isk operator -(Isk a, Isk b) => new(a.Value - b.Value);
    public static Isk operator *(Isk a, double factor) => new(a.Value * factor);
    public static Isk operator *(double factor, Isk a) => new(a.Value * factor);
    public static Isk operator /(Isk a, double divisor) => new(a.Value / divisor);

    public static bool operator >(Isk a, Isk b) => a.Value > b.Value;
    public static bool operator <(Isk a, Isk b) => a.Value < b.Value;
    public static bool operator >=(Isk a, Isk b) => a.Value >= b.Value;
    public static bool operator <=(Isk a, Isk b) => a.Value <= b.Value;

    public int CompareTo(Isk other) => Value.CompareTo(other.Value);

    public override string ToString() => Value.ToString("N2");
}
