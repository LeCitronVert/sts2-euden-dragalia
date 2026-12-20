using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Overdrive;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Raphael's Dragon Ability. Its Gauge Shredder adds up with his Sigil's.</summary>
[Pool(typeof(TokenCardPool))]
public class AngelicJab() : ChargeAbility(4m, 3m, "angelic_jab", 0.66f), IGaugeShredder
{
    private const string GaugeShredderVar = "GaugeShredder";

    public decimal GaugeShredder => DynamicVars[GaugeShredderVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [.. base.CanonicalVars, new DynamicVar(GaugeShredderVar, 400m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GaugeShredderPower>(), .. base.ExtraHoverTips];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
        DynamicVars[nameof(ChargesPower)].UpgradeValueBy(1m);
        DynamicVars[GaugeShredderVar].UpgradeValueBy(100m);
    }
}
