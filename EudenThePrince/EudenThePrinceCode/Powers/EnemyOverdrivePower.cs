using EudenThePrince.EudenThePrinceCode.Overdrive;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// An enemy whose Overdrive Gauge is revealed (<see cref="OverdriveGauges"/>): more Attack damage, until its gauge is empty and
/// again once it recovers. Nothing can block or remove it, like <see cref="BreakPower"/>.
/// </summary>
public class EnemyOverdrivePower : EudenThePrincePower
{
    private const string BonusVar = "Bonus";

    public override PowerType Type => PowerType.None;
    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>In %.</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(BonusVar, 15m)];

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack() ? 1m + DynamicVars[BonusVar].BaseValue / 100m : 1m;
}
