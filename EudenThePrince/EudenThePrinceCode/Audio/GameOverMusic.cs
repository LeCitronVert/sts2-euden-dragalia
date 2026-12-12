using HarmonyLib;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Runs;

namespace EudenThePrince.EudenThePrinceCode.Audio;

/// <summary>
/// The mod's game over theme instead of the game's (see <see cref="MusicReplacement"/> for when), until the main menu's
/// music or a new run. The game also plays its game over sound after a won run: the victory theme replaces it then.
/// </summary>
[HarmonyPatch]
public static class GameOverMusic
{
    private static bool _won;

    [HarmonyPostfix, HarmonyPatch(typeof(RunManager), nameof(RunManager.Launch))]
    public static void NewRun() => _won = false;

    [HarmonyPrefix, HarmonyPatch(typeof(RunManager), nameof(RunManager.OnEnded))]
    public static void RunEnded(bool isVictory) => _won = isVictory;

    [HarmonyPrefix, HarmonyPatch(typeof(NAudioManager), nameof(NAudioManager.PlayMusic))]
    public static bool PlayMusic(string music)
    {
        if (music == TmpSfx.gameOver && MusicReplacement.Applies(RunManager.Instance.DebugOnlyGetState()))
            return !ModMusic.Play(_won ? ModMusic.BossVictory : ModMusic.GameOver);

        StopEndMusic();
        return true;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(NAudioManager), nameof(NAudioManager.StopMusic))]
    public static void StopEndMusic()
    {
        if (ModMusic.IsPlaying(ModMusic.GameOver) || ModMusic.IsPlaying(ModMusic.BossVictory)) ModMusic.Stop();
    }
}
