using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class Zodiark() : DragonCard(CardRarity.Uncommon)
{
    private const string PactVar = "PactPoison";

    public override CardModel Ability => ModelDb.Card<KillerShadow>();
    public override CardModel Ultimate => ModelDb.Card<AccursedVenom>();

    public override decimal PactAttackPoison => DynamicVars[PactVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.FromPower<PoisonPower>()];

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "zodiark_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "zodiark.png");

    protected override void OnUpgrade() => DynamicVars[PactVar].UpgradeValueBy(1m);
}
