using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Upgrading it changes nothing: the sheet has no upgrade for it, but the relic that gives it always upgrades it.</summary>
public class ChronosNyx() : DragonCard(CardRarity.Ancient)
{
    private const string PactVar = "PactStrength";

    public override bool DisablesOtherPacts => true;

    public override decimal PactStrength => Others(Owner).Count() * DynamicVars[PactVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 1m)];

    /// <summary>The player's other Dragons, whose Pacts it disables and which its cards use.</summary>
    public static IEnumerable<DragonCard> Others(Player player) => DragonPile.DragonsOf(player).Where(dragon => dragon is not ChronosNyx);

    public override CardModel Ability => ModelDb.Card<TimesTranscendence>();
    public override CardModel Ultimate => ModelDb.Card<DimensionalOblivion>();

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "chronos_nyx_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "chronos_nyx.png");
}
