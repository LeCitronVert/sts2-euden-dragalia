using BaseLib.Abstracts;
using EudenThePrince.EudenThePrinceCode.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// Picks the Prince's animation for each attack:
/// <list type="bullet">
/// <item>3 hits or more: 3 Spins</item>
/// <item>2 hits: 2 Slashes Backflip</item>
/// <item>Heavy attacks (<see cref="HeavyAttackPatch"/>): Front Flip Attack</item>
/// <item>Anything else: Diagonal Slash</item>
/// </list>
/// The number of hits comes first. An animation with several slashes plays once for the whole attack. As a dragon, he
/// always uses the dragon's own attack.
/// Also replaces Take Damage by Knocked Away when a single hit takes a lot of HP.
/// </summary>
public class AttackAnimations() : CustomSingletonModel(HookType.Combat)
{
    /// <summary>The game's trigger (it also plays the character's attack sound).</summary>
    private const string Generic = "Attack";
    public const string Heavy = "attack_heavy";
    private const string Double = "attack_double";
    private const string Multi = "attack_multi";
    private const string HugeHit = "hit_heavy";

    // When the sword lands in each animation, in seconds
    private const float GenericDelay = 0.3f;
    public const float HeavyDelay = 0.6f;
    private const float DoubleDelay = 0.1f;
    /// <summary>Before each of the 2 slashes, on top of the game's own pause between hits.</summary>
    private const float DoubleWait = 0.2f;
    private const float MultiDelay = 0.6f;
    private const float DragonDelay = 0.65f;

    /// <summary>Part of the max HP a single hit has to take to knock the Prince away.</summary>
    private const decimal HugeHitRatio = 0.25m;

    private static readonly AccessTools.FieldRef<AttackCommand, string?> AnimNameRef =
        AccessTools.FieldRefAccess<AttackCommand, string?>("_attackerAnimName");
    private static readonly AccessTools.FieldRef<AttackCommand, int> HitCountRef =
        AccessTools.FieldRefAccess<AttackCommand, int>("_hitCount");

    public override Task BeforeAttack(AttackCommand command)
    {
        if (command.Attacker is not { } attacker || !IsPrince(attacker)) return Task.CompletedTask;
        // A card with its own animation keeps it
        var name = AnimNameRef(command);
        if (name is not (Generic or Heavy)) return Task.CompletedTask;

        if (attacker.HasPower<ShapeshiftedPower>())
        {
            command.WithAttackerAnim(Generic, DragonDelay).OnlyPlayAnimOnce();
            return Task.CompletedTask;
        }

        var hits = attacker.CombatState is { } combat
            ? Hook.ModifyAttackHitCount(combat, command, HitCountRef(command))
            : HitCountRef(command);
        switch (hits)
        {
            case >= 3:
                PlayAttackSound(attacker);
                command.WithAttackerAnim(Multi, MultiDelay).OnlyPlayAnimOnce();
                break;
            case 2:
                PlayAttackSound(attacker);
                command.WithAttackerAnim(Double, DoubleDelay).OnlyPlayAnimOnce().WithWaitBeforeHit(DoubleWait / 2f, DoubleWait);
                break;
            default:
                command.WithAttackerAnim(name, name == Heavy ? HeavyDelay : GenericDelay);
                break;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (!IsPrince(target) || target.HasPower<ShapeshiftedPower>() || props.HasFlag(ValueProp.SkipHurtAnim)) return;
        if (result.UnblockedDamage < target.MaxHp * HugeHitRatio) return;
        await CreatureCmd.TriggerAnim(target, HugeHit, 0f);
    }

    /// <summary>The game only plays it with its own trigger's name.</summary>
    private static void PlayAttackSound(Creature attacker) => SfxCmd.Play(attacker.Player!.Character.AttackSfx);

    private static bool IsPrince(Creature creature) => creature.Player?.Character is Character.EudenThePrince;
}
