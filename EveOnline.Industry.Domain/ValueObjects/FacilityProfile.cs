namespace EveOnline.Industry.Domain.ValueObjects;

/// <summary>
/// Security status classification for rig bonus scaling.
/// </summary>
public enum SecurityLevel
{
    Highsec,
    Lowsec,
    Nullsec
}

/// <summary>
/// Rig bonus profile for industry rigs installed in a structure.
/// Bonuses scale by security status: highsec 1.0x, lowsec 1.9x, nullsec/wormhole 2.1x.
/// </summary>
public readonly record struct RigBonus(
    double MaterialBonus,
    double TimeBonus)
{
    /// <summary>No rig installed.</summary>
    public static RigBonus None => new(0.0, 0.0);

    /// <summary>T1 rig (e.g., Standup Manufacturing ME I): 2% ME, 20% TE base.</summary>
    public static RigBonus T1 => new(0.02, 0.20);

    /// <summary>T2 rig (e.g., Standup Manufacturing ME II): 2.4% ME, 24% TE base.</summary>
    public static RigBonus T2 => new(0.024, 0.24);

    /// <summary>
    /// Returns the security-scaled ME multiplier for material calculations.
    /// E.g., T1 rig in nullsec: 1 - 0.02 * 2.1 = 0.958
    /// </summary>
    public double GetMaterialMultiplier(SecurityLevel security)
    {
        return 1.0 - MaterialBonus * GetSecurityScale(security);
    }

    /// <summary>
    /// Returns the security-scaled TE multiplier for time calculations.
    /// </summary>
    public double GetTimeMultiplier(SecurityLevel security)
    {
        return 1.0 - TimeBonus * GetSecurityScale(security);
    }

    private static double GetSecurityScale(SecurityLevel security) => security switch
    {
        SecurityLevel.Highsec => 1.0,
        SecurityLevel.Lowsec => 1.9,
        SecurityLevel.Nullsec => 2.1,
        _ => 1.0
    };
}

/// <summary>
/// Represents an industry facility's bonuses for manufacturing, research, etc.
/// Immutable value object with static factories for common EVE structures.
/// </summary>
public readonly record struct FacilityProfile(
    string Name,
    double MaterialBonus,
    double TimeBonus,
    double CostBonus,
    double TaxRate)
{
    /// <summary>NPC Station — no bonuses, standard 10% tax.</summary>
    public static FacilityProfile NpcStation() => new("NPC Station", 0.0, 0.0, 0.0, 0.10);

    /// <summary>Raitaru (medium engineering complex) — 1% ME, 15% time, 3% cost, 0% base tax.</summary>
    public static FacilityProfile Raitaru() => new("Raitaru", 0.01, 0.15, 0.03, 0.0);

    /// <summary>Azbel (large engineering complex) — 1% ME, 20% time, 4% cost, 0% base tax.</summary>
    public static FacilityProfile Azbel() => new("Azbel", 0.01, 0.20, 0.04, 0.0);

    /// <summary>Sotiyo (X-large engineering complex) — 1% ME, 30% time, 5% cost, 0% base tax.</summary>
    public static FacilityProfile Sotiyo() => new("Sotiyo", 0.01, 0.30, 0.05, 0.0);

    /// <summary>Tatara (large refinery — for reactions) — 1% ME, 25% time, 4% cost, 0% base tax.</summary>
    public static FacilityProfile Tatara() => new("Tatara", 0.01, 0.25, 0.04, 0.0);

    /// <summary>Athanor (medium refinery — for reactions) — 1% ME, 20% time, 3% cost, 0% base tax.</summary>
    public static FacilityProfile Athanor() => new("Athanor", 0.01, 0.20, 0.03, 0.0);

    /// <summary>ME multiplier for material calculations: e.g., 0.99 for Raitaru.</summary>
    public double MeMultiplier => 1.0 - MaterialBonus;

    /// <summary>Time multiplier for job duration: e.g., 0.85 for Raitaru.</summary>
    public double TimeMultiplier => 1.0 - TimeBonus;

    /// <summary>Cost multiplier for job cost: e.g., 0.97 for Raitaru.</summary>
    public double CostMultiplier => 1.0 - CostBonus;

    /// <summary>Tax rate as a multiplier for job cost: e.g., 1.10 for NPC Station (10% tax).</summary>
    public double TaxMultiplier => 1.0 + TaxRate;

    /// <summary>All predefined facility profiles.</summary>
    public static FacilityProfile[] All => [NpcStation(), Raitaru(), Azbel(), Sotiyo(), Tatara(), Athanor()];
}
