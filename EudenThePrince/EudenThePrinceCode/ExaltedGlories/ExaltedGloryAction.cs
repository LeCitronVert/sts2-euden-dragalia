using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace EudenThePrince.EudenThePrinceCode.ExaltedGlories;

/// <summary>A click on the full Exalted Glory gauge: goes through the game's action queue, so every player's game runs it.</summary>
public class ExaltedGloryAction(Player player) : GameAction
{
    public override ulong OwnerId => player.NetId;
    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;

    protected override async Task ExecuteAction()
    {
        // It may have waited behind other actions (or been clicked twice)
        if (!ExaltedGloryCharge.CanTrigger(player))
        {
            Cancel();
            return;
        }
        await ExaltedGloryCharge.Trigger(new GameActionPlayerChoiceContext(this), player);
    }

    public override INetAction ToNetAction() => new NetExaltedGloryAction();

    public override string ToString() => $"{nameof(ExaltedGloryAction)} for player {player.NetId}";
}
