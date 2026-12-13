using MegaCrit.Sts2.Core.Entities.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>The owner drains the Overdrive Gauges X% faster, and reveals them if they're the Prince (<see cref="Overdrive.OverdriveGauges"/>).</summary>
public class GaugeShredderPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
