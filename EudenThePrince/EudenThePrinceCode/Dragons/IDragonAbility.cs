namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>A card with the Dragon Ability keyword.</summary>
public interface IDragonAbility
{
    /// <summary>The part of the Shapeshift Gauge it takes, in %.</summary>
    int GaugeCost { get; }
}
