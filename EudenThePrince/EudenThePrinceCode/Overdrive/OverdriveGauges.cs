using BaseLib.Abstracts;
using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Overdrive;

/// <summary>
/// The enemies' Overdrive Gauges. Damage from someone with <see cref="GaugeShredderPower"/>, or from a Force Strike
/// (<see cref="ForceStrikes"/>), reveals an enemy's. Then every ally's unblocked attack damage drains it, and theirs more.
/// At 0, the enemy is stunned and gets <see cref="BreakPower"/>.
/// </summary>
public class OverdriveGauges() : CustomSingletonModel(HookType.Combat)
{
    // The gauge's size is the smallest of these parts of the enemy's max HP and current HP
    private const decimal MaxHpRatio = 0.6m;
    private const decimal CurrentHpRatio = 0.8m;

    // How fast elites and bosses drain
    private const decimal EliteDrain = 0.75m;
    private const decimal BossDrain = 0.5m;

    private const decimal BreakMultiplier = 2m;
    private const decimal StrongBreakMultiplier = 3m;

    /// <summary>Only revealed gauges exist.</summary>
    private static readonly SpireField<Creature, OverdriveGauge?> Gauges = new(() => null);

    public static OverdriveGauge? Of(Creature creature) => Gauges.Get(creature);

    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer is not { Side: CombatSide.Player } || target.Side != CombatSide.Enemy || target.IsDead) return;
        if (target.HasPower<BreakPower>()) return;

        // A pet's damage is its owner's
        var ally = dealer.Player?.Creature ?? dealer.PetOwner?.Creature ?? dealer;
        var shredder = ally.GetPowerAmount<GaugeShredderPower>();
        var forceStrike = ForceStrikes.Multiplier(cardSource);

        var gauge = Of(target);
        if (gauge == null)
        {
            if ((shredder <= 0 && forceStrike <= 1m) || result.TotalDamage <= 0) return;
            // The HP before this hit: it drains the gauge too
            gauge = Create(target, target.CurrentHp + result.UnblockedDamage);
        }

        if (props.IsPoweredAttack())
        {
            var drain = result.UnblockedDamage * (1m + shredder / 100m) * forceStrike * DrainSpeed(target);
            gauge.Value = Math.Max(0m, gauge.Value - drain);
        }
        OverdriveBar.Refresh(target);
        if (gauge.Value <= 0m) await Break(choiceContext, target, ally);
    }

    private static async Task Break(PlayerChoiceContext choiceContext, Creature enemy, Creature ally)
    {
        await CreatureCmd.Stun(enemy);
        // During the enemies' turn, this one doesn't count
        var turns = enemy.CombatState?.CurrentSide == CombatSide.Enemy ? 2 : 1;
        var power = await PowerCmd.Apply<BreakPower>(choiceContext, enemy, turns, ally, null);
        power?.SetMultiplier(Room(enemy) is RoomType.Elite or RoomType.Boss ? StrongBreakMultiplier : BreakMultiplier);
        OverdriveBar.Refresh(enemy);
    }

    /// <summary>After a Break, the gauge starts over, with a size for the HP the enemy has left.</summary>
    public static void Recover(Creature enemy)
    {
        if (Of(enemy) == null) return;
        Create(enemy, enemy.CurrentHp);
        OverdriveBar.Refresh(enemy);
    }

    private static OverdriveGauge Create(Creature enemy, decimal currentHp)
    {
        var gauge = new OverdriveGauge(Math.Max(1m, Math.Min(enemy.MaxHp * MaxHpRatio, currentHp * CurrentHpRatio)));
        Gauges.Set(enemy, gauge);
        return gauge;
    }

    private static decimal DrainSpeed(Creature enemy) => Room(enemy) switch
    {
        RoomType.Elite => EliteDrain,
        RoomType.Boss => BossDrain,
        _ => 1m,
    };

    private static RoomType? Room(Creature enemy) => enemy.CombatState?.Encounter?.RoomType;
}
