using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class Raphael() : AngelCard(CardRarity.Rare)
{
    private const string PactVar = "PactPercent";
    private const string SigilVar = "ForceStrike";

    public override decimal PactBlockedDamage => DynamicVars[PactVar].BaseValue;
    public override decimal SigilForceStrike => DynamicVars[SigilVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 20m), new DynamicVar(SigilVar, 3m)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [.. base.CanonicalKeywords, PrinceKeywords.ForceStrike];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.FromPower<ChargesPower>()];

    protected override void OnUpgrade()
    {
        DynamicVars[PactVar].UpgradeValueBy(5m);
        DynamicVars[SigilVar].UpgradeValueBy(2m);
    }

    public override CardModel Ability => ModelDb.Card<AngelicJab>();
    public override CardModel Ultimate => ModelDb.Card<AngelicJustice>();

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "raphael_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "raphael.png");
}
