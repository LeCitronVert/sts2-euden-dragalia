using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// The end of a player's <see cref="OverdrivePower"/>: they lose the rest of their turn, or the whole next one when it happened during
/// the enemies' turn. Not a debuff, like the enemies' <see cref="BreakPower"/>.
/// </summary>
public class PlayerBreakPower : EudenThePrincePower
{
    /// <summary>Whether a turn was lost to it already.</summary>
    private bool _tookTurn;

    public override PowerType Type => PowerType.None;
    public override PowerStackType StackType => PowerStackType.Single;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        OverdriveBar.Refresh(Owner);
        if (Owner.Player is { PlayerCombatState.Phase: PlayerTurnPhase.Play } player) SkipTurn(player);
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        OverdriveBar.Refresh(oldOwner);
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player) SkipTurn(player);
        return Task.CompletedTask;
    }

    private void SkipTurn(Player player)
    {
        _tookTurn = true;
        Flash();
        PlayerCmd.EndTurn(player, canBackOut: false);
    }

    /// <summary>Until this turn is over: nothing can be played in what's left of it.</summary>
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card.Owner != Owner.Player;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!_tookTurn || !participants.Contains(Owner)) return;
        Owner.GetPower<NewFormPower>()?.SpeedUp();
        await PowerCmd.Remove(this);
    }
}
