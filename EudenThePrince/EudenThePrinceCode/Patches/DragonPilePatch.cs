using EudenThePrince.EudenThePrinceCode.Dragons;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>Dragons start combat in the <see cref="DragonPile"/> instead of the Draw Pile.</summary>
[HarmonyPatch(typeof(Player), nameof(Player.PopulateCombatState))]
public static class DragonPilePatch
{
    [HarmonyPostfix]
    public static void Postfix(Player __instance) => Shapeshifting.MoveDragonsToPile(__instance);
}
