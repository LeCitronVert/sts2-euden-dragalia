using MegaCrit.Sts2.Core.Entities.Players;

namespace EudenThePrince.EudenThePrinceCode.ExaltedGlories;

/// <summary>The Exalted Glory gauge of the whole team in a combat, from the first <see cref="Cards.ExaltedGlory"/> played until it's triggered.</summary>
public class ExaltedGloryState
{
    /// <summary>From 0 to <see cref="ExaltedGloryCharge.Max"/>.</summary>
    public decimal Charge { get; set; }

    /// <summary>Who played it: they can trigger it.</summary>
    public HashSet<Player> Owners { get; } = [];
}
