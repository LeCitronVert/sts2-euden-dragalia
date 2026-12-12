using MegaCrit.Sts2.Core.Entities.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>The owner reveals the Overdrive Gauges and drains them X% faster (<see cref="Overdrive.OverdriveGauges"/>).</summary>
public class GaugeShredderPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
