using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using EudenThePrince.EudenThePrinceCode.Visuals;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Equipment;

/// <summary>Where the player's Equipment is during combat. Its cards are listed when hovering the Dragon Gauge.</summary>
public class EquipmentPile() : CustomPile(Equipped)
{
    [CustomEnum]
    public static PileType Equipped;

    /// <summary>The player's pile in the current combat (null out of combat).</summary>
    public static CardPile? For(Player player) => CustomPiles.GetCustomPile(player.PlayerCombatState, Equipped);

    /// <summary>The player's Equipment in the current combat.</summary>
    public static IReadOnlyList<EquipmentCard> EquipmentOf(Player player) =>
        For(player)?.Cards.OfType<EquipmentCard>().ToList() ?? [];

    public override bool CardShouldBeVisible(CardModel card) => false;

    public override Vector2 GetTargetPosition(CardModel model, Vector2 size) => DragonGauge.ScreenCenter;
}
