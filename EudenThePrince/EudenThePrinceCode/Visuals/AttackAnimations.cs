using BaseLib.Abstracts;
using EudenThePrince.EudenThePrinceCode.Cards;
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
/// <item>Attacks with their own animation (<see cref="Named"/>): the one of the same name in Dragalia Lost, or a chosen one</item>
/// <item>3 hits or more: 3 Spins</item>
/// <item>2 hits: 2 Slashes Backflip</item>
/// <item>Heavy attacks (<see cref="HeavyAttackPatch"/>): Front Flip Attack</item>
/// <item>Anything else: Diagonal Slash</item>
/// </list>
/// The first that fits is used. An animation with several slashes plays once for the whole attack. As a dragon, he uses the
/// dragon's generic attack, except for the dragon's own cards with an animation of the same name (those ask for it themselves).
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

    /// <summary>
    /// The cards with their own animation: its name in tools/import_dl_animations.py, and when its main slash lands.
    /// Every new attack with an animation of the same name in the dl-model viewer goes here. Its effects come with it, once
    /// tools/import_dl_effects.py has run.
    /// </summary>
    private static readonly Dictionary<Type, (string Name, float Delay)> Named = new()
    {
        [typeof(BlazingCirclet)] = ("blazing_circlet", 0.65f), // Spin
        [typeof(ExaltedFire)] = ("exalted_fire", 1.2f),
        [typeof(CombustionSlash)] = ("combustion_slash", 0.4f), // The first of its slashes: it may hit several times
        [typeof(ShadowWeaver)] = ("shadow_weaver", 1.15f),
        [typeof(RadiantBonds)] = ("radiant_bonds", 1.05f),
        [typeof(FloralRevolution)] = ("floral_revolution", 0.75f),
        [typeof(CounterFang)] = ("counter_fang", 1.2f),
        [typeof(TornadoBash)] = ("tornado_bash", 0.7f), // Axe's 1 Spin
        [typeof(SilentReaper)] = ("silent_reaper", 0.9f), // Dagger's Diagonal Spin
        [typeof(MajesticTide)] = ("majestic_tide", 0.85f),
        [typeof(SanctusArrow)] = ("sanctus_arrow", 1.15f), // When the bow is released
        [typeof(DragonbroodDemonspear)] = ("dragonbrood_demonspear", 0.8f),
        [typeof(GracefulBullet)] = ("graceful_bullet", 1.7f), // He spins first
        [typeof(RavensRidicule)] = ("ravens_ridicule", 1.45f), // Waits for the enemy first
        [typeof(ParryingSlash)] = ("parrying_slash", 1.7f), // After the parry
        [typeof(SacredBlade)] = ("sacred_blade", 0.3f),
        [typeof(FaeriePunishment)] = ("faerie_punishment", 0.25f),
        [typeof(ButterflyKiss)] = ("butterfly_kiss", 1.5f),
        [typeof(DragonsClaw)] = ("dragons_claw", 1f),
        [typeof(LovesLiberation)] = ("loves_liberation", 1f),
        [typeof(CarbunculusBalletto)] = ("carbunculus_balletto", 0.5f),
        [typeof(ClemensPunishment)] = ("clemens_punishment", 1f),
        [typeof(DriveBuster)] = ("drive_buster", 0.6f),
        [typeof(RenegadeDragonfall)] = ("renegade_dragonfall", 0.5f), // Bellina's: shown for every character (EffectsForAll)
        [typeof(LightstreamShot)] = ("lightstream_shot", 0.36f), // Manacaster's Burst Shoot
    };

    /// <summary>The ones other characters can have: they keep their own animation, but the effects show too.</summary>
    private static readonly HashSet<Type> EffectsForAll = [typeof(RenegadeDragonfall)];

    /// <summary>Part of the max HP a single hit has to take to knock the Prince away.</summary>
    private const decimal HugeHitRatio = 0.25m;

    private static readonly AccessTools.FieldRef<AttackCommand, string?> AnimNameRef =
        AccessTools.FieldRefAccess<AttackCommand, string?>("_attackerAnimName");
    private static readonly AccessTools.FieldRef<AttackCommand, int> HitCountRef =
        AccessTools.FieldRefAccess<AttackCommand, int>("_hitCount");

#if STS2_BETA
    private static Creature? SingleTarget(AttackCommand command) => command.SingleTarget;
#else
    // Private on live
    private static readonly AccessTools.FieldRef<AttackCommand, Creature?> SingleTargetRef =
        AccessTools.FieldRefAccess<AttackCommand, Creature?>("_singleTarget");

    private static Creature? SingleTarget(AttackCommand command) => SingleTargetRef(command);
#endif

    public override Task BeforeAttack(AttackCommand command)
    {
        if (command.Attacker is not { IsPlayer: true } attacker) return Task.CompletedTask;
        ModelEffects.Aim(attacker, SingleTarget(command));
        // A card with its own animation keeps it
        var name = AnimNameRef(command);
        if (name is not (Generic or Heavy)) return Task.CompletedTask;

        if (attacker.HasPower<ShapeshiftedPower>())
        {
            command.WithAttackerAnim(Generic, DragonDelay).OnlyPlayAnimOnce();
            return Task.CompletedTask;
        }
        if (!IsPrince(attacker))
        {
            if (command.ModelSource?.GetType() is { } card && EffectsForAll.Contains(card))
            {
                ModelEffects.PlayAlone(attacker, Named[card].Name);
                command.WithAttackerAnim(name, Named[card].Delay);
            }
            return Task.CompletedTask;
        }

        if (command.ModelSource is { } source && Named.TryGetValue(source.GetType(), out var named))
        {
            PlayAttackSound(attacker);
            command.WithAttackerAnim(named.Name, named.Delay).OnlyPlayAnimOnce();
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

    /// <summary>A Skill's own animation, or the usual one (Defense Buff for the Prince) for another character.</summary>
    public static async Task PlaySkill(Creature creature, string name, float delay)
    {
        if (creature.Player is not { } player) return;
        if (!IsPrince(creature))
        {
            await CreatureCmd.TriggerAnim(creature, "Cast", player.Character.CastAnimDelay);
            return;
        }
        SfxCmd.Play(player.Character.CastSfx);
        await CreatureCmd.TriggerAnim(creature, name, delay);
    }

    /// <summary>For an attack that deals its damage by itself: its own animation, or the usual one for another character.</summary>
    public static async Task PlayAttack(Creature creature, string name, float delay)
    {
        if (creature.Player is not { } player) return;
        if (!IsPrince(creature))
        {
            await CreatureCmd.TriggerAnim(creature, Generic, player.Character.AttackAnimDelay);
            return;
        }
        PlayAttackSound(creature);
        await CreatureCmd.TriggerAnim(creature, name, delay);
    }

    /// <summary>
    /// Gives an attack one of the Prince's animations, before each hit. Other characters keep theirs. For a card that uses
    /// another one than in <see cref="Named"/>.
    /// </summary>
    public static AttackCommand WithNamedAnim(AttackCommand command, Creature attacker, string name, float delay)
    {
        if (!IsPrince(attacker)) return command;
        PlayAttackSound(attacker);
        return command.WithAttackerAnim(name, delay);
    }

    /// <summary>The game only plays it with its own trigger's name.</summary>
    private static void PlayAttackSound(Creature attacker) => SfxCmd.Play(attacker.Player!.Character.AttackSfx);

    private static bool IsPrince(Creature creature) => creature.Player?.Character is Character.EudenThePrince;
}
