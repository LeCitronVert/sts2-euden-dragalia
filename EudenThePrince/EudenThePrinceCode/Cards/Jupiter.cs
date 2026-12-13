using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class Jupiter() : DragonCard(CardRarity.Uncommon)
{
    private const string PactVar = "PactParalysis";

    public override CardModel Ability => ModelDb.Card<ThunderBolt>();
    public override CardModel Ultimate => ModelDb.Card<LightningRood>();

    public override decimal PactAttackParalysis => DynamicVars[PactVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.FromPower<ParalysisPower>()];

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "jupiter_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "jupiter.png");

    protected override void OnUpgrade() => DynamicVars[PactVar].UpgradeValueBy(1m);
}
