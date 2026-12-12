using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using EudenThePrince.EudenThePrinceCode.Visuals;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>Where the player's Dragons wait during combat, out of the way of everything that draws or moves cards.</summary>
public class DragonPile() : CustomPile(Dragons)
{
    [CustomEnum]
    public static PileType Dragons;

    /// <summary>The player's pile in the current combat (null out of combat).</summary>
    public static CardPile? For(Player player) => CustomPiles.GetCustomPile(player.PlayerCombatState, Dragons);

    /// <summary>The player's Dragons in the current combat.</summary>
    public static IReadOnlyList<DragonCard> DragonsOf(Player player) =>
        For(player)?.Cards.OfType<DragonCard>().ToList() ?? [];

    public override bool CardShouldBeVisible(CardModel card) => false;

    public override Vector2 GetTargetPosition(CardModel model, Vector2 size) => DragonGauge.ScreenCenter;
}
