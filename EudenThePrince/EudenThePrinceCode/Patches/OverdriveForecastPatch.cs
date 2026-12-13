using EudenThePrince.EudenThePrinceCode.Visuals;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>Shows what a card would do to the Overdrive Gauges while it's held over its target, or ready to hit all enemies.</summary>
[HarmonyPatch(typeof(NCardPlay))]
public static class OverdriveForecastPatch
{
    [HarmonyPostfix, HarmonyPatch("OnCreatureHover")]
    public static void Hover(NCardPlay __instance, NCreature creature)
    {
        OverdriveBar.HideForecasts();
        if (CardOf(__instance) is { } card) OverdriveBar.ShowForecast(card, creature.Entity);
    }

    [HarmonyPostfix, HarmonyPatch("OnCreatureUnhover")]
    public static void Unhover() => OverdriveBar.HideForecasts();

    [HarmonyPostfix, HarmonyPatch("ShowMultiCreatureTargetingVisuals")]
    public static void HoverAll(NCardPlay __instance)
    {
        OverdriveBar.HideForecasts();
        if (CardOf(__instance) is not { CombatState: { } combat } card) return;
        var enemies = combat.HittableEnemies;
        // Nobody knows who a random attack will hit, unless there's only one
        if (card.TargetType != TargetType.AllEnemies && !(card.TargetType == TargetType.RandomEnemy && enemies.Count == 1)) return;
        foreach (var enemy in enemies) OverdriveBar.ShowForecast(card, enemy);
    }

    /// <summary>The card was played or put back.</summary>
    [HarmonyPostfix, HarmonyPatch("HideTargetingVisuals")]
    public static void Hide() => OverdriveBar.HideForecasts();

    private static CardModel? CardOf(NCardPlay play) => play.Holder?.CardNode?.Model;
}
