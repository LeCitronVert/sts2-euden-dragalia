using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class Sandalphon() : AngelCard(CardRarity.Rare)
{
    private const string PactVar = "PactCharges";
    private const string SigilVar = "SigilCharges";

    public override decimal PactDebuffCharges => DynamicVars[PactVar].BaseValue;
    public override decimal SigilBuffCharges => DynamicVars[SigilVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 1m), new DynamicVar(SigilVar, 1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.FromPower<ChargesPower>()];

    public override int MaxUpgradeLevel => 0;

    public override CardModel Ability => ModelDb.Card<CelestialSkewer>();
    public override CardModel Ultimate => ModelDb.Card<CelestialCastling>();

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "sandalphon_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "sandalphon.png");
}
