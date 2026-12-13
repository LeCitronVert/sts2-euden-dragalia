using BaseLib.Utils;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Sandalphon's Dragon Ability.</summary>
[Pool(typeof(TokenCardPool))]
public class CelestialSkewer() : ChargeAbility(4m, 3m, "celestial_skewer", 0.95f)
{
    public override int MaxUpgradeLevel => 0;
}
