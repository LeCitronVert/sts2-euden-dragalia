using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// A player's Overdrive (<see cref="NewFormPower"/>): more Attack damage, until the gauge (the amount, at first their max HP) is
/// empty. Unlike the enemies' gauges, every damage they take drains it, even blocked.
/// </summary>
public class OverdrivePower : EudenThePrincePower
{
    private const string BonusVar = "Bonus";

    // What the gauge loses, for each HP lost or damage blocked
    private const decimal AttackDrain = 3m;
    private const decimal OtherDrain = 1m;
    private const decimal BlockedDrain = 0.75m;

    /// <summary>What's left to drain below the amount shown: some hits take a part of a point.</summary>
    private decimal _pending;

    /// <summary>The whole gauge. It may not be the owner's max HP any more.</summary>
    public int Max { get; private set; } = 1;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>In %.</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(BonusVar, 50m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<PlayerBreakPower>()];

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        Max = Math.Max(1, Amount);
        OverdriveAura.Show(Owner);
        OverdriveArc.Show(Owner);
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        OverdriveAura.Remove(oldOwner);
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack() ? 1m + DynamicVars[BonusVar].BaseValue / 100m : 1m;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.IsDead) return;
        _pending += props.IsPoweredAttack()
            ? result.UnblockedDamage * AttackDrain + result.BlockedDamage * BlockedDrain
            : result.UnblockedDamage * OtherDrain;
        var drained = (int)_pending;
        if (drained <= 0) return;
        _pending -= drained;
        SetAmount(Math.Max(Amount - drained, 0));
        if (Amount > 0) return;

        var owner = Owner;
        await PowerCmd.Remove(this);
        await PowerCmd.Apply<PlayerBreakPower>(choiceContext, owner, 1m, owner, null);
    }
}
