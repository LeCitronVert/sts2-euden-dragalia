using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class Kimonotte() : PrincePowerCard<KimonottePower>(2, CardRarity.Uncommon, amount: 3m, upgrade: 1m)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<LifeShieldPower>()];
}
