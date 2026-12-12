using MegaCrit.Sts2.Core.Entities.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>X% more Dragon Energy gained (<see cref="Dragons.Shapeshifting.GainEnergy"/>).</summary>
public class DragonHastePower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
