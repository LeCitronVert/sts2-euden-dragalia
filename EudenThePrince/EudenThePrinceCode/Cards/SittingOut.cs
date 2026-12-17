using BaseLib.Abstracts;
using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>
/// The <see cref="BanishEvil"/> of the deck that aren't in the next fights. They're taken out right after the deck is copied
/// into the Draw Pile (<see cref="Patches.DragonPilePatch"/>), and a fight only counts once it's over.
/// </summary>
public class SittingOut() : CustomSingletonModel(HookType.Combat)
{
    private static readonly SavedSpireField<BanishEvil, int> FightsLeft = new(() => 0, "FightsToSitOut");

    /// <summary>The ones of the deck missing from the current fight.</summary>
    private static readonly SpireField<BanishEvil, bool> IsOut = new(() => false);

    /// <summary>How many fights this card of the deck still sits out.</summary>
    public static int Fights(BanishEvil deckCard) => FightsLeft.Get(deckCard);

    public static void SetFights(BanishEvil deckCard, int fights) => FightsLeft.Set(deckCard, fights);

    public static void TakeOut(Player player)
    {
        if (player.PlayerCombatState is not { } combat) return;
        foreach (var card in combat.DrawPile.Cards.ToList())
        {
            if (card.DeckVersion is not BanishEvil deckCard) continue;
            var isOut = Fights(deckCard) > 0;
            IsOut.Set(deckCard, isOut);
            if (isOut) card.RemoveFromCurrentPile(silent: true);
        }
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        foreach (var card in room.CombatState.Players.SelectMany(player => player.Deck.Cards).OfType<BanishEvil>())
        {
            if (!IsOut.Get(card)) continue;
            IsOut.Set(card, false);
            SetFights(card, Fights(card) - 1);
        }
        return Task.CompletedTask;
    }
}
