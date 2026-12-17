using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Extensions;

/// <summary>The attacks an enemy intends this turn.</summary>
public static class IntendedAttacks
{
    private static IEnumerable<AttackIntent> Of(Creature enemy) => enemy.Monster?.NextMove.Intents.OfType<AttackIntent>() ?? [];

    /// <summary>The hits of one of them, without the ones it lost to <see cref="RavensRidiculePower"/>.</summary>
    public static int HitsOf(Creature enemy, AttackIntent intent) => RavensRidiculePower.HitsLeft(enemy, intent.Repeats);

    /// <summary>All of their hits.</summary>
    public static int Hits(Creature enemy) => Of(enemy).Sum(intent => HitsOf(enemy, intent));

    /// <summary>What they would deal to a player before Block. Unlike the intent's own number, the same on everybody's game.</summary>
    public static int Damage(Creature enemy, Player player)
    {
        if (enemy.CombatState is not { } combat) return 0;
        return Of(enemy).Sum(intent => HitsOf(enemy, intent) * (int)Math.Max(0m, Hook.ModifyDamage(player.RunState, combat,
            player.Creature, enemy, intent.DamageCalc?.Invoke() ?? 0m, ValueProp.Move, null, null, ModifyDamageHookType.All,
            CardPreviewMode.None, out _)));
    }
}
