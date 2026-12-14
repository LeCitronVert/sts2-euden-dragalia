using System.Reflection;
using EudenThePrince.EudenThePrinceCode.Dragons;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>
/// A Dragon offered (card rewards, shops...) to a player who already has it shows what taking it does: the description of theirs once
/// the copy is merged into it (<see cref="DragonCard"/>), then "Lv. X => Y".
/// On the private overload: the public one is so short that it's inlined in its callers, where a patch doesn't apply.
/// </summary>
[HarmonyPatch]
public static class DragonLevelPreviewPatch
{
    /// <summary>While describing the merged Dragon, which would preview itself.</summary>
    [ThreadStatic] private static bool _describing;

    public static MethodBase TargetMethod() => AccessTools.GetDeclaredMethods(typeof(CardModel))
        .Single(method => method.Name == nameof(CardModel.GetDescriptionForPile) && method.GetParameters().Length == 3);

    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, object[] __args, ref string __result)
    {
        // Not the upgrade previews (DescriptionPreviewType.Upgrade)
        if (_describing || Convert.ToInt32(__args[1]) != 0) return;
        if (__instance is not DragonCard { IsMutable: true, Pile: null, Owner: { } owner } offered) return;
        if (CombatManager.Instance.IsInProgress || DragonCard.OwnedCopy(owner, offered) is not { IsUpgradable: true } owned) return;

        _describing = true;
        try
        {
            var merged = (DragonCard)owned.MutableClone();
            for (var i = 0; i < offered.Level && merged.IsUpgradable; i++) merged.UpgradeInternal();
            __result = $"{merged.GetDescriptionForPile(PileType.None)}\n[gold]Lv. {owned.Level} => {merged.Level}[/gold]";
        }
        finally
        {
            _describing = false;
        }
    }
}
