using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>What a Shapeshifted player's gauge is about to lose: to the attacks the enemies intend, then to Poison.</summary>
public static class ShapeshiftForecast
{
    /// <summary>In %, like the gauge, and possibly more than what's left of it. Only for the local player, as the intents are.</summary>
    public static int Of(Player player) =>
        IntendedDamage(player.Creature) + (player.Creature.GetPower<PoisonPower>()?.CalculateTotalDamageNextTurn() ?? 0);

    /// <summary>
    /// The HP all the intended attacks would take, hit by hit, with the current Block and Life Shield. Nothing during the
    /// enemies' turn: nobody knows which hits are still to come.
    /// </summary>
    private static int IntendedDamage(Creature creature)
    {
        if (creature is not { CombatState: { CurrentSide: CombatSide.Player } combat, Player: { } player }) return 0;

        decimal block = creature.Block, shield = creature.GetPowerAmount<LifeShieldPower>(), total = 0m;
        using var scope = new ForecastScope();
        foreach (var enemy in combat.Enemies)
        {
            if (enemy.IsDead || enemy.Monster is not { } monster) continue;
            foreach (var intent in monster.NextMove.Intents.OfType<AttackIntent>())
            {
                decimal damage = intent.GetSingleDamage([creature], enemy);
                for (var i = 0; i < intent.Repeats; i++)
                {
                    var blocked = Math.Min(block, damage);
                    block -= blocked;
                    var lost = HpLoss(enemy, damage - blocked);
                    var absorbed = Math.Min(shield, lost);
                    shield -= absorbed;
                    total += lost - absorbed;
                }
            }
        }
        return (int)total;

        decimal HpLoss(Creature enemy, decimal amount)
        {
            if (amount <= 0m) return 0m;
            // A pet may take it
            if (Hook.ModifyUnblockedDamageTarget(combat, creature, amount, ValueProp.Move, enemy) != creature) return 0m;
            return Math.Max(0m, Math.Floor(Hook.ModifyHpLost(player.RunState, combat, creature, amount, ValueProp.Move, enemy, null,
#if STS2_BETA
                DamagePreviewTiming.Immediate,
#endif
                HpLossHookPhase.All, out _)));
        }
    }
}
