using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using EudenThePrince.EudenThePrinceCode.Visuals;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Wyrmprints;

/// <summary>Where the player's Wyrmprints are during combat. They are listed when hovering the Dragon Gauge.</summary>
public class WyrmprintPile() : CustomPile(Equipped)
{
    [CustomEnum]
    public static PileType Equipped;

    /// <summary>The player's pile in the current combat (null out of combat).</summary>
    public static CardPile? For(Player player) => CustomPiles.GetCustomPile(player.PlayerCombatState, Equipped);

    /// <summary>The player's Wyrmprints in the current combat.</summary>
    public static IReadOnlyList<WyrmprintCard> WyrmprintsOf(Player player) =>
        For(player)?.Cards.OfType<WyrmprintCard>().ToList() ?? [];

    public override bool CardShouldBeVisible(CardModel card) => false;

    public override Vector2 GetTargetPosition(CardModel model, Vector2 size) => DragonGauge.ScreenCenter;
}
