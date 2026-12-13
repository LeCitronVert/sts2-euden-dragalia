using EudenThePrince.EudenThePrinceCode.Visuals;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>Adds the <see cref="LifeShieldBar"/> to the health bars.</summary>
[HarmonyPatch(typeof(NHealthBar), nameof(NHealthBar.RefreshValues))]
public static class LifeShieldBarPatch
{
    [HarmonyPostfix]
    public static void Postfix(NHealthBar __instance, Creature? ____creature)
    {
        if (____creature != null) LifeShieldBar.Refresh(__instance, ____creature);
    }
}
