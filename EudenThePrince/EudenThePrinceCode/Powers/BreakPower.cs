using EudenThePrince.EudenThePrinceCode.Overdrive;
using MegaCrit.Sts2.Core.Combat;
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
/// An enemy whose Overdrive Gauge was emptied: it takes double (elites and bosses: triple) damage until the end of the turn
/// it's stunned for, then its gauge fills back up. The amount is the number of its turns left.
/// Not a debuff: nothing can block or remove it, or the gauge would stay empty.
/// </summary>
public class BreakPower : EudenThePrincePower
{
    private const string MultiplierVar = "Multiplier";

    public override PowerType Type => PowerType.None;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(MultiplierVar, 2m)];

    public void SetMultiplier(decimal multiplier) => DynamicVars[MultiplierVar].BaseValue = multiplier;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) => target == Owner ? DynamicVars[MultiplierVar].BaseValue : 1m;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == Owner.Side) await PowerCmd.Decrement(this);
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        await HolyOppressionPower.BreakEnded();
        if (oldOwner.IsAlive) await OverdriveGauges.Recover(oldOwner);
    }
}
