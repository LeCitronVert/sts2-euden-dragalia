using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;

namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>A click on the Dragon Gauge: goes through the game's action queue, so every player's game runs it.</summary>
public class ShapeshiftAction(Player player) : GameAction
{
    public override ulong OwnerId => player.NetId;
    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;

    protected override async Task ExecuteAction()
    {
        // It may have waited behind other actions (or been clicked twice)
        if (!Shapeshifting.CanShapeshift(player))
        {
            Cancel();
            return;
        }

        var choiceContext = new GameActionPlayerChoiceContext(this);
        var dragons = DragonPile.DragonsOf(player);
        var dragon = dragons[0];
        if (dragons.Count > 1)
        {
            var prompt = new LocString("static_hover_tips", "EUDENTHEPRINCE-DRAGON_GAUGE.choose");
            var prefs = new CardSelectorPrefs(prompt, 1) { Cancelable = true };
            var chosen = await CardSelectCmd.FromSimpleGrid(choiceContext, dragons, player, prefs);
            // Nothing was spent yet
            if (chosen.FirstOrDefault() is not DragonCard choice) return;
            dragon = choice;
        }
        await Shapeshifting.Shapeshift(choiceContext, player, dragon);
    }

    public override INetAction ToNetAction() => new NetShapeshiftAction();

    public override string ToString() => $"{nameof(ShapeshiftAction)} for player {player.NetId}";
}
