using EudenThePrince.EudenThePrinceCode.Extensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Vigor for the owner and any other player who applies a debuff to an enemy, once per turn.</summary>
public class AllianceTriggerPower : EudenThePrincePower
{
    private bool _isUsedThisTurn;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player) _isUsedThisTurn = false;
        return Task.CompletedTask;
    }

    /// <summary>Not the Strength lost to a temporary power: that power counts already.</summary>
    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (_isUsedThisTurn || applier is not { IsPlayer: true, IsAlive: true } || applier == Owner || !Debuffs.IsAppliedToEnemy(power, amount)) return;
        _isUsedThisTurn = true;
        Flash();
        await PowerCmd.Apply<VigorPower>(choiceContext, Owner, Amount, Owner, null);
        await PowerCmd.Apply<VigorPower>(choiceContext, applier, Amount, Owner, null);
    }
}
