using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Every Dragon Energy gain is X% bigger (<see cref="Dragons.Shapeshifting.GainEnergy"/>).</summary>
public class DragonHastePower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>What a creature's gains are multiplied by.</summary>
    public static decimal Multiplier(Creature creature) => 1m + creature.GetPowerAmount<DragonHastePower>() / 100m;
}
