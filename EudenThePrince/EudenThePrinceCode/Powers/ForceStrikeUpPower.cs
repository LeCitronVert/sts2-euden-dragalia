using MegaCrit.Sts2.Core.Entities.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// "Force Strike": the owner's Attacks have X% Gauge Shredder for each different debuff on the enemy
/// (<see cref="Overdrive.GaugeShredding"/>).
/// </summary>
public class ForceStrikeUpPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
