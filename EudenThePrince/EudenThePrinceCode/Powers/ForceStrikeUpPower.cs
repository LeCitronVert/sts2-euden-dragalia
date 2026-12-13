using EudenThePrince.EudenThePrinceCode.Overdrive;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Grants Force Strike to all the owner's Attacks. The amount is the additional gauge damage, in %.</summary>
public class ForceStrikeUpPower : EudenThePrincePower, IForceStrike
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public decimal ForceStrike => 1m + Amount / 100m;
}
