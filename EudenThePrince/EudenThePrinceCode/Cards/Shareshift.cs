using EudenThePrince.EudenThePrinceCode.Wyrmprints;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>What it does is in <see cref="Shareshifting"/>.</summary>
public class Shareshift() : WyrmprintCard(3, CardRarity.Rare)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    /// <summary>What it adds to the other players' Dragon Energy and Shapeshift Gauge, in %: one segment, or two.</summary>
    public int GaugeSize => IsUpgraded ? 100 : 50;

    protected override void OnUpgrade()
    {
        // See GaugeSize
    }
}
