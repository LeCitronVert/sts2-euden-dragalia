using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>"Force Strike". It keeps its old name here for the saves.</summary>
public class ForceStrikeUp() : PrincePowerCard<ForceStrikeUpPower>(2, CardRarity.Uncommon, amount: 50m, upgrade: 50m)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.FromPower<GaugeShredderPower>()];
}
