namespace EudenThePrince.EudenThePrinceCode.Overdrive;

/// <summary>An Attack with Gauge Shredder of its own, or a power that gives some to its owner's Attacks.</summary>
public interface IGaugeShredder
{
    /// <summary>In %.</summary>
    decimal GaugeShredder { get; }
}
