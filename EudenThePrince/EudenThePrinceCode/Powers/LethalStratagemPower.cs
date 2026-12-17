using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Every debuff the owner applies to an enemy is X stronger, whatever its amount. Not twice for a debuff that works by applying another one, like temporary Strength loss: it gives back what it took.</summary>
public class LethalStratagemPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>The debuff being applied right now. Whatever is applied meanwhile is part of it.</summary>
    private PowerModel? _applying;

    /// <summary>What a temporary debuff applies by itself, sometimes after it's done.</summary>
    private (ModelId Id, Creature Target, CardModel? Card)? _partOfTemporary;

    private bool IsMine(PowerModel power, decimal amount, Creature? target, Creature? applier) =>
        applier == Owner && target is not { IsEnemy: false } && power.StackType == PowerStackType.Counter
        && power.GetTypeForAmount(amount) == PowerType.Debuff;

    public override Task BeforePowerAmountChanged(PowerModel power, decimal amount, Creature target, Creature? applier, CardModel? cardSource)
    {
        if (amount == 0m || !IsMine(power, amount, target, applier)) return Task.CompletedTask;
        if (_partOfTemporary is { } part && part.Id == power.Id && part.Target == target && part.Card == cardSource)
        {
            _partOfTemporary = null;
            return Task.CompletedTask;
        }
        if (_applying != null) return Task.CompletedTask;
        _applying = power;
        _partOfTemporary = power is ITemporaryPower temporary ? (temporary.InternallyAppliedPower.Id, target, cardSource) : null;
        return Task.CompletedTask;
    }

    /// <summary>The cards' text asks with the canonical power.</summary>
    public override decimal ModifyPowerAmountGivenAdditive(PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource)
    {
        if ((power.IsMutable && power != _applying) || !IsMine(power, amount, target, giver)) return 0m;
        return amount < 0m ? -Amount : Amount;
    }

    public override Task AfterModifyingPowerAmountGiven(PowerModel power)
    {
        if (power == _applying) _applying = null;
        return Task.CompletedTask;
    }

    /// <summary>In case the enemy died in the middle of it.</summary>
    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        _applying = null;
        _partOfTemporary = null;
        return Task.CompletedTask;
    }
}
