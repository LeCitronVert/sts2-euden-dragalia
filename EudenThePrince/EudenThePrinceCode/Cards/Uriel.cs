using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>What he counts is in <see cref="UrielsPoints"/>. Only the Points he grants grow with his level.</summary>
public class Uriel() : AngelCard(CardRarity.Rare)
{
    private const string PactVar = "PactPoints";
    private const string PactLossVar = "PactLoss";
    private const string SigilVar = "SigilPoints";
    private const string SigilDeathLossVar = "SigilDeathLoss";
    private const string SigilCurseLossVar = "SigilCurseLoss";

    public override decimal PactPoints => DynamicVars[PactVar].BaseValue;
    public decimal PactLoss => DynamicVars[PactLossVar].BaseValue;
    public decimal SigilPoints => DynamicVars[SigilVar].BaseValue;
    public decimal SigilDeathLoss => DynamicVars[SigilDeathLossVar].BaseValue;
    public decimal SigilCurseLoss => DynamicVars[SigilCurseLossVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PactVar, 1m), new DynamicVar(PactLossVar, 1m),
        new DynamicVar(SigilVar, 2m), new DynamicVar(SigilDeathLossVar, 5m), new DynamicVar(SigilCurseLossVar, 2m),
    ];

    protected override void OnUpgrade()
    {
        DynamicVars[PactVar].UpgradeValueBy(1m);
        DynamicVars[SigilVar].UpgradeValueBy(1m);
    }

    public override CardModel Ability => ModelDb.Card<ScorchingLesson>();
    public override CardModel Ultimate => ModelDb.Card<AngelicBlaze>();

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "uriel_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "uriel.png");
}
