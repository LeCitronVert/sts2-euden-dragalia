using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class SkillShift() : PrincePowerCard<SkillShiftPower>(2, CardRarity.Uncommon, 1m, 0m)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. base.CanonicalVars, new EnergyVar(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
