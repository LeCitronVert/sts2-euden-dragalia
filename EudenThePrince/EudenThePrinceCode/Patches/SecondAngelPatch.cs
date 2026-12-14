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
/// A player is never offered a second Angel: card rewards (and anything else made like them), shops and transformations. The one they
/// have can be, like the other Dragons: the copy merges into it (<see cref="DragonCard"/>). Not by a transformation though, which
/// replaces a card without going through what merges them.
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
        originalOptions = WithoutSecondAngel(original.Owner, originalOptions)
            .Where(card => DragonCard.OwnedCopy(original.Owner, card) == null).ToList();

    private static IEnumerable<CardModel> WithoutSecondAngel(Player player, IEnumerable<CardModel> cards)
    {
        var owned = PileType.Deck.GetPile(player).Cards.OfType<AngelCard>().Select(angel => angel.Id).ToHashSet();
        return owned.Count > 0 ? cards.Where(card => card is not AngelCard || owned.Contains(card.Id)).ToList() : cards;
    }
}
