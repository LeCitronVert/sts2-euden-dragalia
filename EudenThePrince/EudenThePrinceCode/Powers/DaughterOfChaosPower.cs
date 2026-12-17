using EudenThePrince.EudenThePrinceCode.Dragons;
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
/// Less damage from attacks, but no shapeshifting and no Pacts (<see cref="Shapeshifting.IsLocked"/>). The amount is the number of
/// turns left, this one included: it goes down after the enemies' turn.
/// </summary>
public class DaughterOfChaosPower : EudenThePrincePower
{
    /// <summary>In %.</summary>
    public const decimal Reduction = 25m;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Reduction", Reduction)];

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && props.IsPoweredAttack() ? 1m - Reduction / 100m : 1m;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Enemy) await PowerCmd.Decrement(this);
    }
}
