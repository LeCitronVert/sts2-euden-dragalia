using EudenThePrince.EudenThePrinceCode.Visuals;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>Adds a <see cref="MiniDragonGauge"/> to each player in multiplayer's list.</summary>
[HarmonyPatch(typeof(NMultiplayerPlayerState), nameof(NMultiplayerPlayerState._Ready))]
public static class MiniDragonGaugePatch
{
    [HarmonyPostfix]
    public static void Postfix(NMultiplayerPlayerState __instance, NHealthBar ____healthBar)
    {
        var gauge = new MiniDragonGauge(__instance.Player, ____healthBar);
        var tree = __instance.GetTree();
        tree.ProcessFrame += gauge.Update;
        gauge.Root.TreeExiting += () => tree.ProcessFrame -= gauge.Update;
    }
}
