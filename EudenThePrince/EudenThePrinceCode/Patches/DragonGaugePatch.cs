using EudenThePrince.EudenThePrinceCode.Visuals;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>Adds the <see cref="DragonGauge"/> to the run's interface.</summary>
[HarmonyPatch(typeof(NGlobalUi), nameof(NGlobalUi._Ready))]
public static class DragonGaugePatch
{
    [HarmonyPostfix]
    public static void Postfix(NGlobalUi __instance)
    {
        var gauge = new DragonGauge(__instance.RelicInventory);
        // Right after the relics, so it draws over them when there are too many
        __instance.RelicInventory.AddSibling(gauge.Root);

        var tree = __instance.GetTree();
        tree.ProcessFrame += gauge.Update;
        gauge.Root.TreeExiting += () => tree.ProcessFrame -= gauge.Update;
    }
}
