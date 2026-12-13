namespace EudenThePrince.EudenThePrinceCode.Overdrive;

/// <summary>An enemy's Overdrive Gauge. It goes down to 0. A new one takes its place after a Break.</summary>
public class OverdriveGauge(decimal max)
{
    public decimal Max { get; } = max;
    public decimal Value { get; set; } = max;
}
