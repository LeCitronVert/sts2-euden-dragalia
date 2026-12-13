using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// The dragon shown in the place of a Shapeshifted player who isn't the Prince (<see cref="Cards.Shareshift"/>). The Prince's
/// own model does it by itself (scenes/prince_visuals.gd).
/// </summary>
public static class DragonStandIn
{
    private const string NodeName = "EudenDragonStandIn";

    public static void Show(NCreature creature, PackedScene scene)
    {
        Remove(creature);
        var dragon = scene.Instantiate<Sprite2D>();
        dragon.Name = NodeName;
        creature.Visuals.AddChild(dragon);
        // A creature's origin is where it stands
        dragon.Position = -dragon.Call("feet_position").AsVector2() * dragon.Scale;
        creature.Body.Visible = false;
        dragon.Call("play_like", "shapeshift");
    }

    public static void Remove(NCreature creature)
    {
        if (Find(creature) is not { } dragon) return;
        // Right away: its name is how it's found
        creature.Visuals.RemoveChild(dragon);
        dragon.QueueFree();
        creature.Body.Visible = true;
    }

    /// <summary>Plays the dragon's animation for one of the game's triggers.</summary>
    public static void Play(NCreature creature, string trigger)
    {
        if (Find(creature) is not { } dragon) return;
        if (trigger == "Dead") Remove(creature);
        else dragon.Call("play_like", trigger.ToLowerInvariant());
    }

    /// <summary>In seconds. 0 when there's no dragon, or it isn't playing it.</summary>
    public static float UltimateTimeLeft(NCreature creature) => Find(creature)?.Call("ultimate_time_left").AsSingle() ?? 0f;

    private static Node? Find(NCreature creature) => creature.Visuals?.GetNodeOrNull(NodeName);
}
