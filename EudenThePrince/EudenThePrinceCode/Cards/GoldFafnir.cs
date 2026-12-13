using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class GoldFafnir() : DragonCard(CardRarity.Common)
{
    private const string PactVar = "PactGold";

    public override decimal PactAttackGold => DynamicVars[PactVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 1m)];

    protected override void OnUpgrade() => DynamicVars[PactVar].UpgradeValueBy(1m);

    public override CardModel Ability => ModelDb.Card<GoldFumble>();
    public override CardModel Ultimate => ModelDb.Card<GoldHeal>();

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "gold_fafnir_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "gold_fafnir.png");
}
