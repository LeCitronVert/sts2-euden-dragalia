using BaseLib.Abstracts;
using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class Midgardsormr() : DragonCard(CardRarity.Basic), ITranscendenceCard
{
    private const string PactVar = "PactDamage";

    public override CardModel Ability => ModelDb.Card<WindwyrmsClaw>();
    public override CardModel Ultimate => ModelDb.Card<TornadoTail>();

    public override decimal PactAttackDamage => DynamicVars[PactVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 1m)];

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "midgardsormr_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "midgardsormr.png");

    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<MidgardsormrZero>();

    protected override void OnUpgrade() => DynamicVars[PactVar].UpgradeValueBy(1m);
}
