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
/// A player is never offered a Dragon that's already in their deck, nor a second Angel: card rewards (and anything else made like them), shops and
/// transformations.
/// </summary>
[HarmonyPatch]
public static class DuplicateDragonPatch
{
    [HarmonyPostfix, HarmonyPatch(typeof(CardCreationOptions), nameof(CardCreationOptions.GetPossibleCards))]
    public static void Rewards(Player player, ref IEnumerable<CardModel> __result) => __result = WithoutOwned(player, __result);

    [HarmonyPostfix, HarmonyPatch(typeof(Hook), nameof(Hook.ModifyMerchantCardPool))]
    public static void Shops(Player player, ref IEnumerable<CardModel> __result) => __result = WithoutOwned(player, __result);

    /// <summary>The transformation's preview uses it too.</summary>
    [HarmonyPrefix, HarmonyPatch(typeof(CardFactory), "GetFilteredTransformationOptions")]
    public static void Transformations(CardModel original, ref IEnumerable<CardModel> originalOptions) =>
        originalOptions = WithoutOwned(original.Owner, originalOptions);

    private static IEnumerable<CardModel> WithoutOwned(Player player, IEnumerable<CardModel> cards)
    {
        var dragons = PileType.Deck.GetPile(player).Cards.OfType<DragonCard>().ToList();
        if (dragons.Count == 0) return cards;
        var owned = dragons.Select(dragon => dragon.Id).ToHashSet();
        var hasAngel = dragons.Any(dragon => dragon is AngelCard);
        return cards.Where(card => !owned.Contains(card.Id) && !(hasAngel && card is AngelCard)).ToList();
    }
}
