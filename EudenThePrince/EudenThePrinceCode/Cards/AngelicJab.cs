using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Overdrive;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Raphael's Dragon Ability. Its Force Strike adds up with his Sigil's.</summary>
[Pool(typeof(TokenCardPool))]
public class AngelicJab() : ChargeAbility(4m, 3m, "angelic_jab", 0.66f), IForceStrike
{
    private const string ForceStrikeVar = "ForceStrike";

    public decimal ForceStrike => DynamicVars[ForceStrikeVar].BaseValue;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [.. base.CanonicalKeywords, PrinceKeywords.ForceStrike];

    protected override IEnumerable<DynamicVar> CanonicalVars => [.. base.CanonicalVars, new DynamicVar(ForceStrikeVar, 5m)];

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
        DynamicVars[nameof(ChargesPower)].UpgradeValueBy(1m);
        DynamicVars[ForceStrikeVar].UpgradeValueBy(1m);
    }
}
