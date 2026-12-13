using EudenThePrince.EudenThePrinceCode.Overdrive;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// Force Strike and more damage for the owner's next Attacks. The amount is how many are left. Each card played has its own,
/// so several of them boost the same Attacks.
/// </summary>
public class LimitBreakerPower : EudenThePrincePower, IForceStrike
{
    private const string ForceStrikeVar = "ForceStrike";

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(ForceStrikeVar, 1m), new ExtraDamageVar(0m)];

    public decimal ForceStrike => DynamicVars[ForceStrikeVar].BaseValue;

    public void SetBonus(decimal forceStrike, decimal damage)
    {
        DynamicVars[ForceStrikeVar].BaseValue = forceStrike;
        DynamicVars.ExtraDamage.BaseValue = damage;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && cardSource is { Type: CardType.Attack } && props.IsPoweredAttack() ? DynamicVars.ExtraDamage.BaseValue : 0m;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Type != CardType.Attack || cardPlay.Card.Owner.Creature != Owner) return;
        // Replays are part of the same Attack
        if (cardPlay.PlayIndex < cardPlay.PlayCount - 1) return;
        await PowerCmd.Decrement(this);
    }
}
