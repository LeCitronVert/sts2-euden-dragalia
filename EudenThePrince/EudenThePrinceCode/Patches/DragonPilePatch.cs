using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Wyrmprints;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>
/// Dragons and Wyrmprints start combat in their own piles (<see cref="DragonPile"/>, <see cref="WyrmprintPile"/>) instead of the
/// Draw Pile. Right after the deck is copied into it: nothing can have been drawn yet, and in multiplayer the game hasn't
/// numbered the cards.
/// </summary>
[HarmonyPatch(typeof(Player), nameof(Player.PopulateCombatState))]
public static class DragonPilePatch
{
    [HarmonyPostfix]
    public static void Postfix(Player __instance, ICombatState state)
    {
        SittingOut.TakeOut(__instance);
        Move<DragonCard>(__instance, DragonPile.For(__instance));
        Move<WyrmprintCard>(__instance, WyrmprintPile.For(__instance));
        // Every player's are in place
        if (__instance == state.Players[^1]) Shareshifting.ShareDragons(state);
    }

    private static void Move<TCard>(Player player, CardPile? pile) where TCard : EudenThePrinceCard
    {
        if (pile == null || player.PlayerCombatState == null) return;
        foreach (var card in player.PlayerCombatState.DrawPile.Cards.OfType<TCard>().ToList())
        {
            card.RemoveFromCurrentPile(silent: true);
            pile.AddInternal(card, silent: true);
        }
    }
}
