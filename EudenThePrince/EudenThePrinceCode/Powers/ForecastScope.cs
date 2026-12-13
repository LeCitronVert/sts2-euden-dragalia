namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// While one is open, the powers that keep track of the HP they save (<see cref="LifeShieldPower"/>,
/// <see cref="DarkDementiaPower"/>) do nothing: the game's hooks can be asked what a hit would take without disturbing them.
/// The forecast then has to count these powers itself.
/// </summary>
public sealed class ForecastScope : IDisposable
{
    public static bool IsOpen { get; private set; }

    public ForecastScope() => IsOpen = true;

    public void Dispose() => IsOpen = false;
}
