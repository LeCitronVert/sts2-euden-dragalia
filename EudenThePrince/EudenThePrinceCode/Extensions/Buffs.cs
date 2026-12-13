using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Extensions;

public static class Buffs
{
    /// <summary>
    /// Whether a change to a power is a buff its owner gains, and not one that wears off. A temporary power isn't one by itself: what
    /// it gives already counted.
    /// </summary>
    public static bool IsGained(PowerModel power, decimal change) =>
        change > 0m && power.GetTypeForAmount(change) == PowerType.Buff && power is not ITemporaryPower;
}
