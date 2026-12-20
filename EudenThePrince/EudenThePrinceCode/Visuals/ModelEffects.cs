using BaseLib.Abstracts;
using EudenThePrince.EudenThePrinceCode.Dragons;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// Aims the models' effects: the slashes, projectiles... that their animations have in Dragalia Lost. The models play them by
/// themselves (scenes/vfx/dl_effects.gd), they only need to know who for. New cards have nothing to do: see
/// tools/import_dl_effects.py.
/// </summary>
public class ModelEffects() : CustomSingletonModel(HookType.Combat)
{
    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        Aim(cardPlay.Player.Creature, cardPlay.Target);
        return Task.CompletedTask;
    }

    /// <summary>The Prince's. Also for another character's attack that has one of his animations: only its effects show.</summary>
    public static readonly string PrinceModelPath = Path.Join(MainFile.ResPath, "scenes", "prince_model.tscn");

    /// <summary>How long the effects can last after their animation, in seconds.</summary>
    private const float EffectsLeft = 2f;

    /// <summary>Shows the effects of one of the Prince's animations where another character stands, without him.</summary>
    public static void PlayAlone(Creature creature, string animation)
    {
        if (NCombatRoom.Instance is not { } room || room.GetCreatureNode(creature) is not { } node) return;
        var model = DragonPreloader.Get(PrinceModelPath).Instantiate<Sprite2D>();
        model.SelfModulate = Colors.Transparent;
        room.CombatVfxContainer.AddChild(model);
        if (node.Body.Scale.X < 0f) model.Scale *= new Vector2(-1f, 1f);
        model.GlobalPosition = node.GlobalPosition - model.Call("feet_position").AsVector2() * model.Scale;
        AimAtEnemies(creature, model);
        var player = model.Get("animations").As<AnimationPlayer>();
        player.Play(animation);

        var tween = model.CreateTween();
        tween.TweenInterval(player.GetAnimation(animation).Length + EffectsLeft);
        tween.TweenCallback(Callable.From(model.QueueFree));
    }

    /// <summary>For a model that isn't the creature's own.</summary>
    public static void AimAtEnemies(Creature creature, Node2D model)
    {
        if (NCombatRoom.Instance is { } room) Aim(room, model, creature.CombatState?.HittableEnemies ?? []);
    }

    /// <summary>For a model that isn't the creature's own: at that creature itself.</summary>
    public static void AimAt(Creature creature, Node2D model)
    {
        if (NCombatRoom.Instance is { } room) Aim(room, model, [creature]);
    }

    /// <summary>At a creature, or at the middle of the enemies when there's none in particular.</summary>
    public static void Aim(Creature creature, Creature? target)
    {
        if (NCombatRoom.Instance is not { } room) return;
        if ((ShapeshiftVisuals.FindDragon(creature) ?? ShapeshiftVisuals.FindModel(creature)) is not Node2D model) return;
        Aim(room, model, target != null && target != creature ? [target] : creature.CombatState?.HittableEnemies ?? []);
    }

    private static void Aim(NCombatRoom room, Node2D model, IEnumerable<Creature> creatures)
    {
        var nodes = creatures.Select(c => room.GetCreatureNode(c)).OfType<NCreature>().ToList();
        if (nodes.Count == 0) return;
        model.Call("aim", Middle(nodes.Select(node => node.VfxSpawnPosition)), Middle(nodes.Select(node => node.GlobalPosition)),
            room.CombatVfxContainer);
    }

    private static Vector2 Middle(IEnumerable<Vector2> points) =>
        new(points.Average(point => point.X), points.Average(point => point.Y));
}
