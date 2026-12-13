using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class Mercury() : DragonCard(CardRarity.Uncommon)
{
    private const string PactVar = "PactBlock";

    public override CardModel Ability => ModelDb.Card<MotherlyScolding>();
    public override CardModel Ultimate => ModelDb.Card<Hydrocannon>();

    public override decimal PactAttackBlock => DynamicVars[PactVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.Static(StaticHoverTip.Block)];

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "mercury_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "mercury.png");

    protected override void OnUpgrade() => DynamicVars[PactVar].UpgradeValueBy(1m);
}
