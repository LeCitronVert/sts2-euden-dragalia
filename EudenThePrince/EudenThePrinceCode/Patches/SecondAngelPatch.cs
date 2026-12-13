using EudenThePrince.EudenThePrinceCode.Dragons;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>
/// A player is never offered a second Angel: card rewards (and anything else made like them), shops and transformations. They can have
/// several copies of the other Dragons.
/// </summary>
[HarmonyPatch]
public static class SecondAngelPatch
{
    [HarmonyPostfix, HarmonyPatch(typeof(CardCreationOptions), nameof(CardCreationOptions.GetPossibleCards))]
    public static void Rewards(Player player, ref IEnumerable<CardModel> __result) => __result = WithoutSecondAngel(player, __result);

    [HarmonyPostfix, HarmonyPatch(typeof(Hook), nameof(Hook.ModifyMerchantCardPool))]
    public static void Shops(Player player, ref IEnumerable<CardModel> __result) => __result = WithoutSecondAngel(player, __result);

    /// <summary>The transformation's preview uses it too.</summary>
    [HarmonyPrefix, HarmonyPatch(typeof(CardFactory), "GetFilteredTransformationOptions")]
    public static void Transformations(CardModel original, ref IEnumerable<CardModel> originalOptions) =>
        originalOptions = WithoutSecondAngel(original.Owner, originalOptions);

    private static IEnumerable<CardModel> WithoutSecondAngel(Player player, IEnumerable<CardModel> cards) =>
        PileType.Deck.GetPile(player).Cards.Any(card => card is AngelCard) ? cards.Where(card => card is not AngelCard).ToList() : cards;
}
