using EudenThePrince.EudenThePrinceCode.Visuals;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>Plays the <see cref="AdventureTransition"/> when the local player starts or continues a run as the Prince.</summary>
[HarmonyPatch]
public static class AdventureTransitionPatch
{
    /// <summary>There are no transitions at all at the fastest speed.</summary>
    private static bool IsSkipped => SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant;

    /// <summary>The voice line waits for the run to start, unless there's none.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(SfxCmd), nameof(SfxCmd.Play), typeof(string), typeof(float))]
    public static bool HoldVoice(string sfx) => sfx != AdventureTransition.VoicePath || IsSkipped;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NTransition), nameof(NTransition.FadeOut))]
    public static bool Play(NTransition __instance, string transitionPath, CancellationToken? cancelToken, ref Task __result)
    {
        if (transitionPath != AdventureTransition.MaterialPath || IsSkipped) return true;
        __result = AdventureTransition.Play(__instance, cancelToken);
        return false;
    }
}
