using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;

namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>
/// Loads the Dragons' models in the background once their player has enough Dragon Energy to shapeshift, so the game
/// doesn't freeze when they do. They then stay in memory.
/// </summary>
public static class DragonPreloader
{
    private static readonly HashSet<string> Loading = [];
    private static readonly Dictionary<string, PackedScene> Loaded = [];

    /// <summary>To call whenever the player may have got enough Dragon Energy.</summary>
    public static void Update(Player player)
    {
        // Never while the game loads or leaves a room
        if (!CombatManager.Instance.IsInProgress || CombatManager.Instance.IsOverOrEnding) return;
        if (Shapeshifting.Energy(player) < Shapeshifting.EnergyCost) return;
        foreach (var dragon in DragonPile.DragonsOf(player)) Preload(dragon.ModelPath);
    }

    /// <summary>For a model that isn't a Dragon's, too.</summary>
    public static void Preload(string path)
    {
        if (Loaded.ContainsKey(path) || Loading.Contains(path)) return;
        // On a single thread (no sub-threads): the game's own loader is known to get stuck with several
        if (ResourceLoader.LoadThreadedRequest(path, useSubThreads: false) == Error.Ok) Loading.Add(path);
    }

    /// <summary>The model's scene. Waits for it if it isn't loaded yet.</summary>
    public static PackedScene Get(string path)
    {
        if (Loaded.TryGetValue(path, out var scene)) return scene;
        var preloaded = Loading.Remove(path) ? ResourceLoader.LoadThreadedGet(path) as PackedScene : null;
        return Loaded[path] = preloaded ?? GD.Load<PackedScene>(path);
    }
}
