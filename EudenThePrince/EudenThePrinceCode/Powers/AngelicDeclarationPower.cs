using EudenThePrince.EudenThePrinceCode.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>How much <see cref="AngelicDeclaration"/> was powered up, for the rest of the combat.</summary>
public class AngelicDeclarationPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
