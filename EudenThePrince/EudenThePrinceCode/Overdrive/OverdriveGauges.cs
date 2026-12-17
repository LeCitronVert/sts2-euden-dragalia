using BaseLib.Abstracts;
using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using EudenThePrince.EudenThePrinceCode.Wyrmprints;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Overdrive;

/// <summary>
/// The enemies' Overdrive Gauges. The Prince's damage reveals an enemy's, if he has <see cref="GaugeShredderPower"/> or it's
/// from a Force Strike (<see cref="ForceStrikes"/>). Nobody else can reveal one. Then every ally's unblocked attack damage
/// drains it, and more with these two. The other characters' drains it faster too (<see cref="HiddenShredding"/>).
/// Until it's empty, the enemy hits harder (<see cref="EnemyOverdrivePower"/>). At 0, it's stunned and gets <see cref="BreakPower"/>,
/// and every player is rewarded (<see cref="RewardPlayers"/>).
/// </summary>
public class OverdriveGauges() : CustomSingletonModel(HookType.Combat)
{
    // The gauge's size, in parts of the enemy's max HP: the first one's, and what each Break adds to the next ones
    private const decimal FirstSize = 0.75m;
    private const decimal SizePerBreak = 0.2m;

    // How fast elites and bosses drain
    private const decimal EliteDrain = 0.75m;
    private const decimal BossDrain = 0.5m;

    // The other characters' hidden bonus: from this one for a hit of WeakHit damage or less, down to that one from StrongHit
    private const decimal WeakHitShredding = 1m;
    private const decimal StrongHitShredding = 0.25m;
    private const decimal WeakHit = 6m;
    private const decimal StrongHit = 30m;

    private const decimal BreakMultiplier = 2m;
    private const decimal StrongBreakMultiplier = 3m;

    // What every player gets when an enemy enters Break
    private const decimal BreakEnergy = 1m;
    private const decimal BreakStars = 1m;
    private const decimal BreakCards = 1m;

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
        var prevented = DarkDementiaPower.TakePrevented(dealer, target);

        var gauge = Of(target);
        if (gauge == null)
        {
            if (!IsPrince(ally)) return;
            if ((ally.GetPowerAmount<GaugeShredderPower>() <= 0 && ForceStrikes.Multiplier(cardSource) <= 1m) || result.TotalDamage + prevented <= 0) return;
            gauge = Create(target, 0);
        }

        if (props.IsPoweredAttack())
        {
            var drain = Drain(target, ally, cardSource, result.UnblockedDamage + prevented, result.BlockedDamage);
            gauge.Value = Math.Max(0m, gauge.Value - drain);
        }
        OverdriveBar.Refresh(target);
        if (gauge.Value <= 0m) await Break(choiceContext, target, ally);
        else await EnterOverdrive(choiceContext, target, ally);
    }

    /// <summary>What a hit that takes this much HP, and this much Block, takes from the enemy's gauge.</summary>
    public static decimal Drain(Creature enemy, Creature ally, CardModel? card, decimal hpLost, decimal blocked) =>
        hpLost * (1m + ally.GetPowerAmount<GaugeShredderPower>() / 100m + HiddenShredding(ally, hpLost + blocked))
               * ForceStrikes.Multiplier(card) * DrainSpeed(enemy);

    /// <summary>
    /// The Gauge Shredder that the other characters have without being told: the weaker the hit, the more. Block counts in its
    /// strength, or a strong hit that's almost blocked would pass for a weak one.
    /// </summary>
    private static decimal HiddenShredding(Creature ally, decimal hitDamage)
    {
        if (ally.Player == null || IsPrince(ally)) return 0m;
        var strength = (Math.Clamp(hitDamage, WeakHit, StrongHit) - WeakHit) / (StrongHit - WeakHit);
        return WeakHitShredding + (StrongHitShredding - WeakHitShredding) * strength;
    }

    private static bool IsPrince(Creature creature) => creature.Player?.Character is Character.EudenThePrince;

    /// <summary>Breaks an enemy at once, whatever was left of its gauge, even if it wasn't revealed. Not if it's already in Break.</summary>
    public static async Task ForceBreak(PlayerChoiceContext choiceContext, Creature enemy, Creature ally)
    {
        if (enemy.IsDead || enemy.HasPower<BreakPower>()) return;
        (Of(enemy) ?? Create(enemy, 0)).Value = 0m;
        await Break(choiceContext, enemy, ally);
    }

    private static async Task EnterOverdrive(PlayerChoiceContext choiceContext, Creature enemy, Creature? ally)
    {
        if (!enemy.HasPower<EnemyOverdrivePower>()) await PowerCmd.Apply<EnemyOverdrivePower>(choiceContext, enemy, 1m, ally, null);
    }

    private static async Task Break(PlayerChoiceContext choiceContext, Creature enemy, Creature ally)
    {
        if (enemy.GetPower<EnemyOverdrivePower>() is { } overdrive) await PowerCmd.Remove(overdrive);
        await CreatureCmd.Stun(enemy);
        // During the enemies' turn, this one doesn't count
        var turns = enemy.CombatState?.CurrentSide == CombatSide.Enemy ? 2 : 1;
        var power = await PowerCmd.Apply<BreakPower>(choiceContext, enemy, turns, ally, null);
        power?.SetMultiplier(Room(enemy) is RoomType.Elite or RoomType.Boss ? StrongBreakMultiplier : BreakMultiplier);
        OverdriveBar.Refresh(enemy);
        if (power == null || enemy.CombatState is not { } combat) return;
        await RewardPlayers(choiceContext, combat);
        await WyrmprintEvents.EnemyBroken(choiceContext, combat);
    }

    /// <summary>Whoever caused the Break, and whatever their character. While Shapeshifted, they can't draw.</summary>
    private static async Task RewardPlayers(PlayerChoiceContext choiceContext, ICombatState combat)
    {
        foreach (var player in combat.Players.Where(player => player.Creature.IsAlive).ToList())
        {
            await PlayerCmd.GainEnergy(BreakEnergy, player);
            await PlayerCmd.GainStars(BreakStars, player);
            await CardPileCmd.Draw(choiceContext, BreakCards, player);
        }
    }

    /// <summary>After a Break, the gauge starts over, bigger than the last one.</summary>
    public static async Task Recover(Creature enemy)
    {
        if (Of(enemy) is not { } gauge) return;
        Create(enemy, gauge.Breaks + 1);
        OverdriveBar.Refresh(enemy);
        await EnterOverdrive(new ThrowingPlayerChoiceContext(), enemy, null);
    }

    private static OverdriveGauge Create(Creature enemy, int breaks)
    {
        var gauge = new OverdriveGauge(Math.Max(1m, enemy.MaxHp * (FirstSize + SizePerBreak * breaks)), breaks);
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
