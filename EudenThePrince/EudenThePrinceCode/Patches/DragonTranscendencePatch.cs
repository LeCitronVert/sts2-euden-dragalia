using EudenThePrince.EudenThePrinceCode.Dragons;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>A Dragon that transcends keeps all its levels: the game only upgrades the new card once.</summary>
[HarmonyPatch(typeof(ArchaicTooth), "GetTranscendenceTransformedCard")]
public static class DragonTranscendencePatch
{
    [HarmonyPostfix]
    public static void Postfix(CardModel starterCard, CardModel __result)
    {
        if (starterCard is not DragonCard || __result is not DragonCard) return;
        while (__result.CurrentUpgradeLevel < starterCard.CurrentUpgradeLevel && __result.IsUpgradable)
        {
            __result.UpgradeInternal();
            __result.FinalizeUpgradeInternal();
        }
    }
}
