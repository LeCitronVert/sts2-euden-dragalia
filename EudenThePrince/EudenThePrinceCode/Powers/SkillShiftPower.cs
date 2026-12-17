using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Energy when the owner plays a card of another type than the one before, even from an earlier turn. The amount is how many times it can each turn.</summary>
public class SkillShiftPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    private const decimal EnergyPerShift = 1m;

    private int _turn;
    private int _timesThisTurn;

    /// <summary>The last card's. Nothing to compare the first one with.</summary>
    private CardType? _lastType;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner.Creature != Owner || !cardPlay.IsFirstInSeries || Owner.Player is not { } player) return;
        var isShift = _lastType != null && _lastType != cardPlay.Card.Type;
        _lastType = cardPlay.Card.Type;
        if (!isShift) return;

        var turn = player.PlayerCombatState?.TurnNumber ?? 0;
        if (turn != _turn) (_turn, _timesThisTurn) = (turn, 0);
        if (_timesThisTurn >= Amount) return;
        _timesThisTurn++;
        Flash();
        await PlayerCmd.GainEnergy(EnergyPerShift, player);
    }
}
