using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>What the starter <see cref="Midgardsormr"/> transcends into.</summary>
public class MidgardsormrZero() : DragonCard(CardRarity.Ancient)
{
    private const string PactVar = "PactDamage";

    public override decimal PactAttackDamage => DynamicVars[PactVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 5m)];

    public override CardModel Ability => ModelDb.Card<PrimalSweep>();
    public override CardModel Ultimate => ModelDb.Card<PrimalTempest>();

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "midgardsormr_zero_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "midgardsormr_zero.png");
}
