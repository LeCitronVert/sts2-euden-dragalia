using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Runs;

namespace EudenThePrince.EudenThePrinceCode.Audio;

/// <summary>The shapeshift theme replaces the run's music while the local player is Shapeshifted.</summary>
[HarmonyPatch]
public static class ShapeshiftMusic
{
    public static void Start(Player player)
    {
        if (!LocalContext.IsMe(player)) return;
        if (ModMusic.Play(ModMusic.Shapeshifting)) Proxy(NRunMusicController.Instance)?.Call("stop_music");
    }

    public static void Stop(Player player)
    {
        if (!LocalContext.IsMe(player) || !ModMusic.IsPlaying(ModMusic.Shapeshifting)) return;
        ModMusic.Stop();
        ResumeRunMusic();
    }

    /// <summary>
    /// The encounter's own music during a fight that has one (bosses), else the act's, on the current room's part.
    /// (The game's StopCustomMusic always resumes on the after-combat part and drops a boss's music.)
    /// </summary>
    private static void ResumeRunMusic()
    {
        if (NRunMusicController.Instance is not { } controller || Proxy(controller) is not { } proxy) return;
        if (CombatManager.Instance.IsInProgress
            && CombatManager.Instance.DebugOnlyGetState()?.Encounter is { HasBgm: true } encounter)
        {
            proxy.Call("update_music", encounter.CustomBgm);
            return;
        }

        var traverse = Traverse.Create(controller);
        if (traverse.Field<string?>("_currentTrack").Value is not { } track) return;
        proxy.Call("update_music", track);
        if (traverse.Field<IRunState>("_runState").Value?.CurrentRoom is { } room)
            proxy.Call("update_global_parameter", "Progress", Convert.ToInt32(traverse.Method("GetTrack", room.RoomType).GetValue()));
    }

    /// <summary>Other music starts, or the run is left.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.UpdateMusic))]
    [HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.PlayCustomMusic))]
    [HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.StopMusic))]
    public static void OtherMusic()
    {
        if (ModMusic.IsPlaying(ModMusic.Shapeshifting)) ModMusic.Stop();
    }

    private static Node? Proxy(NRunMusicController? controller) =>
        controller == null ? null : Traverse.Create(controller).Field<Node>("_proxy").Value;
}
