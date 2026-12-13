using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class Ramiel() : AngelCard(CardRarity.Rare)
{
    private const string PactVar = "PactPoison";
    private const string SigilVar = "SigilPower";

    public override decimal PactTurnPoison => DynamicVars[PactVar].BaseValue;
    public override decimal SigilDeclaration => DynamicVars[SigilVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 1m), new DynamicVar(SigilVar, 1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [.. base.ExtraHoverTips, HoverTipFactory.FromPower<PoisonPower>()];

    public override CardModel Ability => ModelDb.Card<AngelicLesson>();
    public override CardModel Ultimate => ModelDb.Card<AngelicDeclaration>();

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "ramiel_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "ramiel.png");
}
