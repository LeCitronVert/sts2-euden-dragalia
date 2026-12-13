using EudenThePrince.EudenThePrinceCode.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>What some Dragons' cards turn into damage (<see cref="ChargeUltimate"/>). Kept until the end of combat.</summary>
public class ChargesPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
