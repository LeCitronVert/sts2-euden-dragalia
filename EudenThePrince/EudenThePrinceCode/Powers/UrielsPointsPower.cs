using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Shows its owner the Points that Uriel counted (<see cref="UrielsPoints"/>): they may be 0 or less, so they aren't its amount.</summary>
public class UrielsPointsPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.None;
    public override PowerStackType StackType => PowerStackType.Counter;

    private const string PointsVar = "Points";

    public override int DisplayAmount => DynamicVars[PointsVar].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PointsVar, 0m)];

    public void Show(int points)
    {
        DynamicVars[PointsVar].BaseValue = points;
        InvokeDisplayAmountChanged();
    }
}
