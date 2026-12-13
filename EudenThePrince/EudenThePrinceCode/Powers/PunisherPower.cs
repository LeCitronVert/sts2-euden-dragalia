using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>More Attack damage to enemies with some debuffs. The amount is in %.</summary>
public abstract class PunisherPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>How many times the bonus applies to this enemy.</summary>
    protected abstract int Count(Creature target);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && target != null && props.IsPoweredAttack() ? 1m + Count(target) * Amount / 100m : 1m;
}
