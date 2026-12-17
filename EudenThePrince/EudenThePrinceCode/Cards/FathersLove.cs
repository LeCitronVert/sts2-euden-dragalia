using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Wyrmprints;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>More Dragon Energy can be stored (<see cref="Shapeshifting.Capacity"/>). The Shapeshift Gauge stays the same.</summary>
public class FathersLove() : WyrmprintCard(0, CardRarity.Rare)
{
    private const string EnergyVar = "DragonEnergy";

    /// <summary>In %. Copies add up.</summary>
    public int ExtraEnergy => DynamicVars[EnergyVar].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(EnergyVar, 50m)];

    protected override void OnUpgrade() => DynamicVars[EnergyVar].UpgradeValueBy(50m);
}
