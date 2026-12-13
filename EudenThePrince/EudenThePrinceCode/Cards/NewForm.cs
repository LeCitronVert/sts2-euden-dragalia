using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class NewForm() : PrincePowerCard<NewFormPower>(3, CardRarity.Rare, 1m, 0m)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<OverdrivePower>(), HoverTipFactory.FromPower<PlayerBreakPower>()];

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
