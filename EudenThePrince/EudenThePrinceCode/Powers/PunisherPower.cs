using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// More damage to enemies in some state. The amount is in %. All of the owner's Punishers add up into a single bonus, which the
/// first one gives.
/// </summary>
public abstract class PunisherPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>Whether it's for Attacks only.</summary>
    protected virtual bool OnlyAttacks => true;

    /// <summary>How many times the bonus applies to this enemy.</summary>
    protected abstract int Count(Creature target);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || target == null) return 1m;
        var punishers = Owner.Powers.OfType<PunisherPower>().ToList();
        if (punishers.FirstOrDefault() != this) return 1m;
        return 1m + punishers.Where(punisher => !punisher.OnlyAttacks || props.IsPoweredAttack())
            .Sum(punisher => punisher.Count(target) * punisher.Amount) / 100m;
    }
}
