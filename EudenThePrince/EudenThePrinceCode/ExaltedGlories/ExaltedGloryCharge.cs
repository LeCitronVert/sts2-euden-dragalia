using BaseLib.Abstracts;
using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.ExaltedGlories;

/// <summary>
/// Fills the team's Exalted Glory gauge: each hit a player (or their pet) deals to an enemy, and each one that takes their HP, gives
/// 1 point and their Dragon Haste. Once it's full, whoever readied it can trigger it: everybody's chosen cards are played for free.
/// </summary>
public class ExaltedGloryCharge() : CustomSingletonModel(HookType.Combat)
{
    /// <summary>The size of the gauge for each player in the fight.</summary>
    private const decimal PointsPerPlayer = 50m;
    private const decimal Gain = 1m;

    private static readonly SpireField<ICombatState, ExaltedGloryState?> States = new(() => null);

    /// <summary>Null when it isn't readied.</summary>
    public static ExaltedGloryState? Of(ICombatState combat) => States.Get(combat);

    public static decimal Max(ICombatState combat) => PointsPerPlayer * combat.Players.Count;

    public static void Ready(Player player)
    {
        if (player.Creature.CombatState is not { } combat) return;
        if (Of(combat) is not { } state) States.Set(combat, state = new ExaltedGloryState());
        state.Owners.Add(player);
    }

    public static bool CanTrigger(Player player) =>
        CombatManager.Instance.IsInProgress
        && player.Creature is { IsAlive: true, CombatState: { } combat }
        && player.PlayerCombatState?.Phase == PlayerTurnPhase.Play
        && Of(combat) is { } state && state.Owners.Contains(player) && state.Charge >= Max(combat);

    public static async Task Trigger(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature.CombatState is not { } combat) return;
        // Right away: what these cards deal doesn't charge it again
        States.Set(combat, null);
        await AttackAnimations.PlaySkill(player.Creature, "exalted_glory", 0.95f);
        foreach (var ally in combat.Players.ToList())
        {
            foreach (var card in ExaltedGloryPile.CardsOf(ally)) await CardCmd.AutoPlay(choiceContext, card, null);
        }
    }

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if ((dealer?.Player ?? dealer?.PetOwner) is { } player && target.Side == CombatSide.Enemy && result.TotalDamage > 0) Charge(player);
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target.Player is { } player && result.UnblockedDamage > 0) Charge(player);
        return Task.CompletedTask;
    }

    private static void Charge(Player player)
    {
        if (player.Creature.CombatState is not { } combat || Of(combat) is not { } state) return;
        state.Charge = Math.Min(Max(combat), state.Charge + Gain + player.Creature.GetPowerAmount<DragonHastePower>());
    }
}
