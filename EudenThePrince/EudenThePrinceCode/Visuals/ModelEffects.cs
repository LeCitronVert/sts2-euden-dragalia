using BaseLib.Abstracts;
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

    /// <summary>At a creature, or at the middle of the enemies when there's none in particular.</summary>
    public static void Aim(Creature creature, Creature? target)
    {
        if (NCombatRoom.Instance is not { } room) return;
        if ((ShapeshiftVisuals.FindDragon(creature) ?? ShapeshiftVisuals.FindModel(creature)) is not { } model) return;
        var creatures = target != null && target != creature ? [target] : creature.CombatState?.HittableEnemies ?? [];
        var nodes = creatures.Select(c => room.GetCreatureNode(c)).OfType<NCreature>().ToList();
        if (nodes.Count == 0) return;
        model.Call("aim", Middle(nodes.Select(node => node.VfxSpawnPosition)), Middle(nodes.Select(node => node.GlobalPosition)),
            room.CombatVfxContainer);
    }

    private static Vector2 Middle(IEnumerable<Vector2> points) =>
        new(points.Average(point => point.X), points.Average(point => point.Y));
}
