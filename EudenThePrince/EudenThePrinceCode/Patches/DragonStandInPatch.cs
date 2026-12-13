using EudenThePrince.EudenThePrinceCode.Visuals;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>The <see cref="DragonStandIn"/> plays the animations of the player it hides.</summary>
[HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
public static class DragonStandInPatch
{
    [HarmonyPrefix]
    public static void Prefix(NCreature __instance, string trigger) => DragonStandIn.Play(__instance, trigger);
}
