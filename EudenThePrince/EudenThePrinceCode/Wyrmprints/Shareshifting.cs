using BaseLib.Abstracts;
using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Wyrmprints;

/// <summary>
/// What <see cref="Shareshift"/> does for each of the other players: a (longer) gauge, a copy of one of its owner's Dragons,
/// and, for those without a relic that gives Dragon Energy, the same energy as Shining Pact: they'd have no way to fill it.
/// </summary>
public class Shareshifting() : CustomSingletonModel(HookType.Combat)
{
    private const decimal EnergyGain = 1m;

    /// <summary>What the other players' Shareshifts add to this player's gauges, in %.</summary>
    public static int SharedGauge(Player player) =>
        player.Creature.CombatState?.Players.Where(other => other != player).SelectMany(CardsOf).Sum(card => card.GaugeSize) ?? 0;

    private static IEnumerable<Shareshift> CardsOf(Player player) => WyrmprintPile.WyrmprintsOf(player).OfType<Shareshift>();

    /// <summary>At the start of combat, once every player's Dragons are in their Dragon Pile.</summary>
    public static void ShareDragons(ICombatState combat)
    {
        // Picked from everyone's own Dragons, before anybody gets a copy
        var gifts = combat.Players
            .Select(owner => (Owner: owner, Count: CardsOf(owner).Count(), Dragons: DragonPile.DragonsOf(owner)))
            .Where(gift => gift.Count > 0 && gift.Dragons.Count > 0).ToList();
        foreach (var (owner, count, dragons) in gifts)
        {
            foreach (var player in combat.Players.Where(other => other != owner))
            {
                for (var i = 0; i < count; i++)
                {
                    if (owner.RunState.Rng.CombatCardGeneration.NextItem(dragons) is { } dragon) Give(combat, player, dragon);
                }
            }
        }
    }

    private static void Give(ICombatState combat, Player player, DragonCard dragon)
    {
        var copy = combat.CreateCard(dragon.CanonicalInstance, player);
        while (copy.CurrentUpgradeLevel < dragon.CurrentUpgradeLevel)
        {
            copy.UpgradeInternal();
            copy.FinalizeUpgradeInternal();
        }
        DragonPile.For(player)?.AddInternal(copy, silent: true);
    }

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer?.Player is { } player && target.Side == CombatSide.Enemy && result.TotalDamage > 0) GainEnergy(player);
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target.Player is { } player && result.UnblockedDamage > 0 && CombatManager.Instance.IsInProgress) GainEnergy(player);
        return Task.CompletedTask;
    }

#if STS2_BETA
    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
#else
    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented,
        float deathAnimLength)
#endif
    {
        if (wasRemovalPrevented || creature.CombatState is not { } combat) return Task.CompletedTask;
        foreach (var player in combat.Players) GainEnergy(player, DragonEnergyRelic.KillEnergy);
        return Task.CompletedTask;
    }

    /// <summary>The cards of the event A Dragon's Shape, for another character: they'd have no way to fill their gauge either.</summary>
    private static bool HasEventCard(Player player) => player.Deck.Cards.Any(card => card is Andromeda or RenegadeQueen);

    private static void GainEnergy(Player player, decimal energy = EnergyGain)
    {
        if (player.Relics.Any(relic => relic is DragonEnergyRelic)) return;
        if (SharedGauge(player) > 0 || HasEventCard(player)) Shapeshifting.GainEnergy(player, energy);
    }
}
