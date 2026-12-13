using MegaCrit.Sts2.Core.Runs;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>The Prince's victory animation, along with the boss victory theme (<see cref="Audio.BossVictoryMusic"/>).</summary>
public static class VictoryAnimation
{
    /// <summary>For every Prince of the party.</summary>
    public static void Play(IRunState run)
    {
        foreach (var player in run.Players) ShapeshiftVisuals.FindModel(player.Creature)?.Call("celebrate");
    }
}
