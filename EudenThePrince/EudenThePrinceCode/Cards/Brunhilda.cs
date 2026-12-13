using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class Brunhilda() : DragonCard(CardRarity.Uncommon)
{
    private const string PactVar = "PactBurn";

    public override CardModel Ability => ModelDb.Card<FireBreath>();
    public override CardModel Ultimate => ModelDb.Card<Muspelheim>();

    public override decimal PactAttackBurn => DynamicVars[PactVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.FromPower<BurnPower>()];

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "brunhilda_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "brunhilda.png");

    protected override void OnUpgrade() => DynamicVars[PactVar].UpgradeValueBy(1m);
}
