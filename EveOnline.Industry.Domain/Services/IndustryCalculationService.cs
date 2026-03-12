using System;

namespace EveOnline.Industry.Domain.Services;

/// <summary>
/// Pure domain calculation functions for EVE Online industry (manufacturing, research, invention).
/// All methods are static and side-effect free for full unit testability.
/// </summary>
public static class IndustryCalculationService
{
    /// <summary>
    /// Calculates adjusted material quantity after applying ME level and facility/rig bonuses.
    /// EVE formula: max(runs, ceil(baseQuantity * runs * (1 - meLevel/100) * facilityMeBonus * rigMeBonus))
    /// </summary>
    /// <param name="baseQuantity">Base material quantity from the blueprint (per single run)</param>
    /// <param name="runs">Number of manufacturing runs</param>
    /// <param name="meLevel">Material Efficiency level (0-10)</param>
    /// <param name="facilityMeBonus">Facility ME multiplier (e.g., 0.99 for -1% bonus). Default 1.0.</param>
    /// <param name="rigMeBonus">Rig ME multiplier (e.g., 0.98 for -2% bonus). Default 1.0.</param>
    /// <returns>Adjusted total material quantity across all runs</returns>
    public static long CalculateAdjustedMaterials(
        long baseQuantity,
        int runs,
        int meLevel,
        double facilityMeBonus = 1.0,
        double rigMeBonus = 1.0)
    {
        if (runs <= 0) return 0;
        if (baseQuantity <= 0) return 0;

        var meMultiplier = 1.0 - meLevel / 100.0;
        var adjusted = baseQuantity * (double)runs * meMultiplier * facilityMeBonus * rigMeBonus;
        var ceiled = (long)Math.Ceiling(adjusted);

        // EVE enforces a minimum of 1 material per run (i.e., minimum = runs)
        return Math.Max(runs, ceiled);
    }

    /// <summary>
    /// Calculates adjusted job duration after applying TE level and facility/rig/skill bonuses.
    /// Formula: baseTime * (1 - teLevel/100) * facilityTimeBonus * rigTimeBonus * skillBonus
    /// </summary>
    /// <param name="baseTime">Base job time from the blueprint (per single run)</param>
    /// <param name="runs">Number of runs</param>
    /// <param name="teLevel">Time Efficiency level (0-20)</param>
    /// <param name="facilityTimeBonus">Facility time multiplier (e.g., 0.85 for -15%). Default 1.0.</param>
    /// <param name="rigTimeBonus">Rig time multiplier. Default 1.0.</param>
    /// <param name="skillBonus">Skill time multiplier (e.g., 0.80 for Advanced Industry V). Default 1.0.</param>
    /// <returns>Adjusted total job duration across all runs</returns>
    public static TimeSpan CalculateJobTime(
        TimeSpan baseTime,
        int runs,
        int teLevel,
        double facilityTimeBonus = 1.0,
        double rigTimeBonus = 1.0,
        double skillBonus = 1.0)
    {
        if (runs <= 0) return TimeSpan.Zero;

        var teMultiplier = 1.0 - teLevel / 100.0;
        var totalSeconds = baseTime.TotalSeconds * runs * teMultiplier
                           * facilityTimeBonus * rigTimeBonus * skillBonus;

        return TimeSpan.FromSeconds(Math.Max(0, totalSeconds));
    }

    /// <summary>
    /// Calculates the ISK cost of an industry job (installation fee).
    /// Formula: estimatedItemValue * systemCostIndex * runs * facilityTaxRate
    /// </summary>
    /// <param name="estimatedItemValue">CCP's estimated item value (adjusted price from ESI)</param>
    /// <param name="systemCostIndex">System cost index for the activity type (0.0 - ~0.5)</param>
    /// <param name="runs">Number of runs</param>
    /// <param name="facilityTaxRate">Facility tax multiplier (e.g., 1.10 for 10% tax). Default 1.0.</param>
    /// <returns>Total job installation cost in ISK</returns>
    public static double CalculateJobCost(
        double estimatedItemValue,
        double systemCostIndex,
        int runs,
        double facilityTaxRate = 1.0)
    {
        if (runs <= 0) return 0;

        return estimatedItemValue * systemCostIndex * runs * facilityTaxRate;
    }

    /// <summary>
    /// Calculates invention success probability after applying encryptor and skill modifiers.
    /// Formula: baseProbability * (1 + encryptorModifier) * (1 + skillModifier)
    /// </summary>
    /// <param name="baseProbability">Base invention probability from the blueprint (e.g., 0.34)</param>
    /// <param name="encryptorModifier">Encryptor probability modifier (e.g., 0.2 for +20%). Default 0.0.</param>
    /// <param name="skillModifier">Skill probability modifier. Default 0.0.</param>
    /// <returns>Adjusted invention probability (clamped to 0.0 - 1.0)</returns>
    public static double CalculateInventionProbability(
        double baseProbability,
        double encryptorModifier = 0.0,
        double skillModifier = 0.0)
    {
        var probability = baseProbability * (1.0 + encryptorModifier) * (1.0 + skillModifier);
        return Math.Clamp(probability, 0.0, 1.0);
    }

    /// <summary>
    /// Calculates expected number of invention attempts needed for one success.
    /// </summary>
    public static double CalculateExpectedInventionAttempts(double successProbability)
    {
        if (successProbability <= 0) return double.PositiveInfinity;
        return Math.Ceiling(1.0 / successProbability);
    }

    /// <summary>
    /// Calculates material quantity for a single run (for display purposes).
    /// Uses the same formula as CalculateAdjustedMaterials but returns per-run value.
    /// </summary>
    public static long CalculateAdjustedMaterialsPerRun(
        long baseQuantity,
        int meLevel,
        double facilityMeBonus = 1.0,
        double rigMeBonus = 1.0)
    {
        if (baseQuantity <= 0) return 0;

        var meMultiplier = 1.0 - meLevel / 100.0;
        var adjusted = baseQuantity * meMultiplier * facilityMeBonus * rigMeBonus;
        var ceiled = (long)Math.Ceiling(adjusted);

        return Math.Max(1, ceiled);
    }
}
