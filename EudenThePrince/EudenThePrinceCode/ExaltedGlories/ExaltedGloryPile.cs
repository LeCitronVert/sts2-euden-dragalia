using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using EudenThePrince.EudenThePrinceCode.Visuals;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.ExaltedGlories;

/// <summary>Where the cards a player chose for <see cref="Cards.ExaltedGlory"/> wait to be played.</summary>
public class ExaltedGloryPile() : CustomPile(Glory)
{
    [CustomEnum]
    public static PileType Glory;

    /// <summary>The player's pile in the current combat (null out of combat).</summary>
    public static CardPile? For(Player player) => CustomPiles.GetCustomPile(player.PlayerCombatState, Glory);

    public static IReadOnlyList<CardModel> CardsOf(Player player) => For(player)?.Cards.ToList() ?? [];

    public override bool CardShouldBeVisible(CardModel card) => false;

    public override Vector2 GetTargetPosition(CardModel model, Vector2 size) => ExaltedGloryGauge.ScreenCenter;
}
