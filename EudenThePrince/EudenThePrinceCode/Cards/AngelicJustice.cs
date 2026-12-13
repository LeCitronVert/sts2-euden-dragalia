using BaseLib.Utils;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Raphael's Dragon Ultimate.</summary>
[Pool(typeof(TokenCardPool))]
public class AngelicJustice() : ChargeUltimate(10m, 0.52f)
{
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);
}
