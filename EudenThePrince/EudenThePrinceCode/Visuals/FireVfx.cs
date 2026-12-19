using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>Flames made with Dragalia Lost's own textures (tools/import_dl_effects.py), for an attack to show.</summary>
public static class FireVfx
{
    /// <summary>From the mouth of the dragon shown in the attacker's place. It waits for the right moment of its animation.</summary>
    public static Node2D? Breath(Creature attacker, Creature target)
    {
        if (ShapeshiftVisuals.FindDragon(attacker) is not { } dragon) return null;
        if (NCombatRoom.Instance?.GetCreatureNode(target) is not { } node) return null;
        var breath = Load("fire_breath");
        breath.Call("setup", dragon, node.VfxSpawnPosition);
        return breath;
    }

    /// <summary>Bursting on the creature.</summary>
    public static Node2D? Impact(Creature target)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(target) is not { } node) return null;
        var impact = Load("fire_impact");
        impact.GlobalPosition = node.VfxSpawnPosition;
        return impact;
    }

    private static Node2D Load(string scene) =>
        GD.Load<PackedScene>(Path.Join(MainFile.ResPath, "scenes", "vfx", $"{scene}.tscn")).Instantiate<Node2D>();
}
