using EudenThePrince.EudenThePrinceCode.Dragons;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>A dragon that appears behind a player for one animation, without them becoming it (<see cref="Cards.Andromeda"/>).</summary>
public static class DragonCameo
{
    private const string NodeName = "EudenDragonCameo";

    /// <summary>From the player's feet, when they face right.</summary>
    private static readonly Vector2 Behind = new(-110f, -45f);

    private const float FadeIn = 0.2f;
    private const float FadeOut = 0.35f;
    /// <summary>Its effects may last longer than its animation, and go away with it.</summary>
    private const float EffectsLeft = 2f;

    public static void Play(Creature creature, DragonCard dragon, string animation)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(creature) is not { Visuals: { } visuals } node) return;
        if (visuals.GetNodeOrNull(NodeName) is { } previous)
        {
            visuals.RemoveChild(previous);
            previous.QueueFree();
        }

        var model = DragonPreloader.Get(dragon.ModelPath).Instantiate<Sprite2D>();
        model.Name = NodeName;
        model.SelfModulate = Colors.White with { A = 0f };
        visuals.AddChild(model);
        visuals.MoveChild(model, 0);
        // The game mirrors the body when the player faces left (Surrounded)
        var side = node.Body.Scale.X < 0f ? -1f : 1f;
        model.Scale = model.Scale with { X = Math.Abs(model.Scale.X) * side };
        model.Position = Behind * new Vector2(side, 1f) - model.Call("feet_position").AsVector2() * model.Scale;

        // What it does is for the player: so are its effects
        ModelEffects.AimAt(creature, model);
        var player = model.Get("animations").As<AnimationPlayer>();
        var length = player.GetAnimation(animation).Length;
        player.Play(animation);

        var tween = model.CreateTween();
        tween.TweenProperty(model, "self_modulate:a", 1f, FadeIn);
        tween.TweenInterval(Math.Max(length - FadeIn - FadeOut, 0f));
        tween.TweenProperty(model, "self_modulate:a", 0f, FadeOut);
        tween.TweenInterval(EffectsLeft);
        tween.TweenCallback(Callable.From(model.QueueFree));
    }
}
