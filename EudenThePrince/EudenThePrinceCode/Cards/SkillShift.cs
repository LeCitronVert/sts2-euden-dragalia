using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class SkillShift() : PrincePowerCard<SkillShiftPower>(2, CardRarity.Rare, amount: 1m, upgrade: 1m)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [.. base.CanonicalVars, new EnergyVar(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [];
}
