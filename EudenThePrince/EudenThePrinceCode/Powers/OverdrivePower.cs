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
/// A player's Overdrive (<see cref="NewFormPower"/>, <see cref="Cards.RenegadeQueen"/>): more Attack damage, the more is left of the gauge (the amount, at first their
/// max HP), until it's empty. Only unblocked attack damage drains it. The Dragon Energy they gain fills it back up.
/// </summary>
public class OverdrivePower : EudenThePrincePower
{
    private const string BonusVar = "Bonus";

    /// <summary>The bonus with a full gauge, in %.</summary>
    private const decimal FullBonus = 50m;

    /// <summary>What the gauge loses for each HP lost to an attack.</summary>
    private const decimal AttackDrain = 3m;

    /// <summary>What's left to add to the amount shown: the Dragon Energy can give a part of a point.</summary>
    private decimal _pending;

    /// <summary>The whole gauge. It may not be the owner's max HP any more.</summary>
    public int Max { get; private set; } = 1;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>In %, for what's left of the gauge.</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(BonusVar, FullBonus)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<PlayerBreakPower>()];

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        Max = Math.Max(1, Amount);
        OverdriveBar.Refresh(Owner);
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        OverdriveBar.Refresh(oldOwner);
        return Task.CompletedTask;
    }

    /// <summary>For an Overdrive that doesn't start with a full gauge: how much of it is filled, from 0 to 1.</summary>
    public void StartAt(decimal ratio) => ChangeGauge(Math.Ceiling(ratio * Max) - Max);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack() ? 1m + DynamicVars[BonusVar].BaseValue / 100m : 1m;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.IsDead || !props.IsPoweredAttack() || result.UnblockedDamage <= 0) return;
        ChangeGauge(-result.UnblockedDamage * AttackDrain);
        if (Amount > 0) return;

        var owner = Owner;
        await PowerCmd.Remove(this);
        await PowerCmd.Apply<PlayerBreakPower>(choiceContext, owner, 1m, owner, null);
    }

    /// <summary>Fills part of the gauge back up, from 0 to 1 for all of it. What's over a full one is lost.</summary>
    public void Refill(decimal ratio)
    {
        // Already empty: the Break is coming
        if (Amount > 0) ChangeGauge(ratio * Max);
    }

    private void ChangeGauge(decimal change)
    {
        var exact = Math.Clamp(Amount + _pending + change, 0m, Max);
        var shown = (int)exact;
        _pending = exact - shown;
        // First, for whatever the new amount refreshes
        DynamicVars[BonusVar].BaseValue = Math.Round(FullBonus * shown / Max);
        SetAmount(shown);
        OverdriveBar.Refresh(Owner);
    }
}
