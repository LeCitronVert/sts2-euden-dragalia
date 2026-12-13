using BaseLib.Utils;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Sandalphon's Dragon Ultimate.</summary>
[Pool(typeof(TokenCardPool))]
public class CelestialCastling() : ChargeUltimate(10m, 0.75f)
{
    public override int MaxUpgradeLevel => 0;
}
