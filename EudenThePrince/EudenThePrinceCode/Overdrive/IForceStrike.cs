namespace EudenThePrince.EudenThePrinceCode.Overdrive;

/// <summary>A card with Force Strike, or a power that gives it to its owner's Attacks.</summary>
public interface IForceStrike
{
    /// <summary>What the damage to the Overdrive Gauge is multiplied by.</summary>
    decimal ForceStrike { get; }
}
