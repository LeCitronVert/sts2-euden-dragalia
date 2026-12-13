namespace EudenThePrince.EudenThePrinceCode.Overdrive;

/// <summary>An enemy's Overdrive Gauge. It goes down to 0. A new one takes its place after a Break.</summary>
public class OverdriveGauge(decimal max, int breaks)
{
    public decimal Max { get; } = max;

    /// <summary>How many Breaks the enemy went through before this gauge.</summary>
    public int Breaks { get; } = breaks;

    public decimal Value { get; set; } = max;
}
