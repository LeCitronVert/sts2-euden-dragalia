using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Has two Dragon Ultimates and no Dragon Ability.</summary>
public class Elysium() : DragonCard(CardRarity.Rare)
{
    private const string PactVar = "PactGauge";

    public override decimal PactTurnGauge => DynamicVars[PactVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 2m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.FromPower<GaugeShredderPower>(), HoverTipFactory.FromPower<GaugePunisherPower>()];

    public override CardModel Ability => ModelDb.Card<HolyOppression>();
    public override CardModel Ultimate => ModelDb.Card<HolyBastion>();

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "elysium_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "elysium.png");
}
