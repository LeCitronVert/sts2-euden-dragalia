using EudenThePrince.EudenThePrinceCode.Visuals;
using HarmonyLib;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Godot;

namespace EudenThePrince.EudenThePrinceCode.Audio;

/// <summary>
/// Once a boss is beaten, its music gives way to the mod's victory theme until the next room (see
/// <see cref="MusicReplacement"/> for when). It keeps playing in the run's last room, like a boss's music does.
/// </summary>
[HarmonyPatch]
public static class BossVictoryMusic
{
    private static IRunState? Run => RunManager.Instance.DebugOnlyGetState();

    /// <summary>In a beaten boss's room.</summary>
    private static bool ShouldPlay(IRunState? run) =>
        run?.CurrentRoom is CombatRoom { RoomType: RoomType.Boss, IsPreFinished: true }
        && !CombatManager.Instance.IsInProgress
        && MusicReplacement.Applies(run);

    /// <summary>The game calls this when a fight is won and when a room is entered.</summary>
    [HarmonyPrefix, HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.UpdateTrack), new Type[] { })]
    public static void UpdateTrack(NRunMusicController __instance)
    {
        var run = Run;
        if (ShouldPlay(run))
        {
            if (!ModMusic.IsPlaying(ModMusic.BossVictory) && ModMusic.Play(ModMusic.BossVictory))
                Proxy(__instance)?.Call("stop_music");
            // Even when the music is muted
            VictoryAnimation.Play(run!);
            return;
        }

        if (!ModMusic.IsPlaying(ModMusic.BossVictory) || run?.CurrentRoom is { IsVictoryRoom: true }) return;
        // Next room of the same act (a second boss): the act's music comes back
        ModMusic.Stop();
        if (Traverse.Create(__instance).Field<string?>("_currentTrack").Value is { } track)
            Proxy(__instance)?.Call("update_music", track);
    }

    /// <summary>Next act: its own music starts.</summary>
    [HarmonyPrefix, HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.UpdateMusic))]
    public static void UpdateMusic(NRunMusicController __instance)
    {
        if (!ModMusic.IsPlaying(ModMusic.BossVictory)) return;
        ModMusic.Stop();
        // It doesn't restart a track it believes is still playing
        Traverse.Create(__instance).Field<string?>("_currentTrack").Value = null;
    }

    /// <summary>A boss's or event's own music, or the end of the run.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.PlayCustomMusic))]
    [HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.StopMusic))]
    public static void OtherMusic()
    {
        if (ModMusic.IsPlaying(ModMusic.BossVictory)) ModMusic.Stop();
    }

    /// <summary>The rewards screen's victory jingle would play over the theme's own fanfare.</summary>
    [HarmonyPrefix, HarmonyPatch(typeof(NDebugAudioManager), nameof(NDebugAudioManager.Play))]
    public static bool RewardsJingle(string streamName) => streamName != TmpSfx.victory || !ShouldPlay(Run);

    private static Node? Proxy(NRunMusicController controller) => Traverse.Create(controller).Field<Node>("_proxy").Value;
}
