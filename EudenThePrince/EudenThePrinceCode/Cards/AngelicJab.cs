using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Raphael's Dragon Ability.</summary>
[Pool(typeof(TokenCardPool))]
public class AngelicJab() : ChargeAbility(4m, 3m, "angelic_jab", 0.66f)
{
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
        DynamicVars[nameof(ChargesPower)].UpgradeValueBy(1m);
    }
}
