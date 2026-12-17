using EudenThePrince.EudenThePrinceCode.Extensions;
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

/// <summary>
/// What a Shapeshifted player is about to lose: to the end of their turn, the attacks the enemies intend, then Poison.
/// </summary>
/// <param name="Gauge">In %, like the gauge, and never more than what's left of it.</param>
/// <param name="Hp">What the gauge can't take.</param>
public readonly record struct ShapeshiftForecast(int Gauge, int Hp)
{
    /// <summary>Only for the local player, as the intents are.</summary>
    public static ShapeshiftForecast Of(Player player)
    {
        var creature = player.Creature;
        var gauge = creature.GetPowerAmount<ShapeshiftedPower>();
        // This one never takes HP
        var drained = creature.CombatState?.CurrentSide == CombatSide.Player ? Math.Min(gauge, Shapeshifting.EndTurnDrain) : 0;
        var damage = IntendedDamage(creature) + (creature.GetPower<PoisonPower>()?.CalculateTotalDamageNextTurn() ?? 0);
        var taken = Math.Min(gauge - drained, damage);
        return new ShapeshiftForecast(drained + taken, damage - taken);
    }

    /// <summary>
    /// The HP all the intended attacks would take, hit by hit, with the current Block and Life Shield. Nothing during the
    /// enemies' turn: nobody knows which hits are still to come.
    /// </summary>
    private static int IntendedDamage(Creature creature)
    {
        if (creature is not { CombatState: { CurrentSide: CombatSide.Player } combat, Player: { } player }) return 0;

        decimal block = creature.Block, shield = creature.GetPowerAmount<LifeShieldPower>(), total = 0m;
        // The pets that take hits for the player, and their HP left
        var pets = new Dictionary<Creature, decimal>();
        using var scope = new ForecastScope();
        foreach (var enemy in combat.Enemies)
        {
            if (enemy.IsDead || enemy.Monster is not { } monster) continue;
            foreach (var intent in monster.NextMove.Intents.OfType<AttackIntent>())
            {
                decimal damage = intent.GetSingleDamage([creature], enemy);
                for (var i = 0; i < IntendedAttacks.HitsOf(enemy, intent); i++)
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
            // A pet may take it, or as much as it can
            var receiver = Hook.ModifyUnblockedDamageTarget(combat, creature, amount, ValueProp.Move, enemy);
            if (receiver != creature)
            {
                var hp = pets.GetValueOrDefault(receiver, receiver.CurrentHp);
                pets[receiver] = Math.Max(0m, hp - amount);
                amount -= hp;
                if (amount <= 0m) return 0m;
            }
            return Math.Max(0m, Math.Floor(Hook.ModifyHpLost(player.RunState, combat, creature, amount, ValueProp.Move, enemy, null,
#if STS2_BETA
                DamagePreviewTiming.Immediate,
#endif
                HpLossHookPhase.All, out _)));
        }
    }
}
