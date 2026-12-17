using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Wyrmprints;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Halves the Shapeshift Gauge (<see cref="Shapeshifting.GaugeCapacity"/>) and slows Dragon Energy down, but upgrades the deck's Dragons after each fight.</summary>
public class BrokenIdentity() : WyrmprintCard(1, CardRarity.Rare)
{
    private const string UpgradesVar = "Upgrades";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<DragonHastePower>(20m), new DynamicVar(UpgradesVar, 1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DragonHastePower>()];

    public override async Task OnCombatStart() =>
        await PowerCmd.Apply<DragonHastePower>(new ThrowingPlayerChoiceContext(), Owner.Creature,
            -DynamicVars[nameof(DragonHastePower)].BaseValue, Owner.Creature, this);

    public override Task OnCombatEnd()
    {
        foreach (var dragon in PileType.Deck.GetPile(Owner).Cards.OfType<DragonCard>().ToList())
        {
            for (var i = 0; i < DynamicVars[UpgradesVar].IntValue && dragon.IsUpgradable; i++) CardCmd.Upgrade(dragon);
        }
        return Task.CompletedTask;
    }

    protected override void OnUpgrade() => DynamicVars[UpgradesVar].UpgradeValueBy(1m);
}
