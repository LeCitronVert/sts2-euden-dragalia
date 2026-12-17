using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Every Dragon Energy gain is X% bigger, or smaller below 0 (<see cref="Dragons.Shapeshifting.GainEnergy"/>).</summary>
public class DragonHastePower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool AllowNegative => true;

    /// <summary>What a creature's gains are multiplied by.</summary>
    public static decimal Multiplier(Creature creature) => Math.Max(1m + creature.GetPowerAmount<DragonHastePower>() / 100m, 0m);
}
