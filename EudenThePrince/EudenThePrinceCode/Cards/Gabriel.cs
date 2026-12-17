using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class Gabriel() : AngelCard(CardRarity.Rare)
{
    private const string PactVar = "PactLifeShield";
    private const string SigilVar = "SigilLifeShield";

    public override decimal PactAttackLifeShield => DynamicVars[PactVar].BaseValue;
    public override decimal SigilEnergyLifeShield => DynamicVars[SigilVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 1m), new DynamicVar(SigilVar, 3m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.FromPower<LifeShieldPower>()];

    public override CardModel Ability => ModelDb.Card<AngelicEmbrace>();
    public override CardModel Ultimate => ModelDb.Card<AngelicDevotion>();

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "gabriel_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "gabriel.png");
}
