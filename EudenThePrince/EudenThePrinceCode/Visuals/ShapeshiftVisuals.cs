using EudenThePrince.EudenThePrinceCode.Dragons;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>Swaps the Prince's model for a dragon's and back (scenes/prince_visuals.gd does it).</summary>
public static class ShapeshiftVisuals
{
    public static void Show(Creature creature, DragonCard dragon) =>
        FindModel(creature)?.Call("shapeshift", GD.Load<PackedScene>(dragon.ModelPath));

    /// <summary>Nothing happens if he isn't a dragon.</summary>
    public static void Revert(Creature creature) => FindModel(creature)?.Call("revert");

    private static Node? FindModel(Creature creature) =>
        NCombatRoom.Instance?.GetCreatureNode(creature) is { } node ? FindModel(node) : null;

    private static Node? FindModel(Node node) =>
        node.HasMethod("shapeshift") ? node : node.GetChildren().Select(FindModel).FirstOrDefault(found => found != null);
}
