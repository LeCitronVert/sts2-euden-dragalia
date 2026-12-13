using MegaCrit.Sts2.Core.Entities.Creatures;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>X% more damage to enemies in <see cref="BreakPower"/>, and not only from Attacks.</summary>
public class GaugePunisherPower : PunisherPower
{
    protected override bool OnlyAttacks => false;

    protected override int Count(Creature target) => target.HasPower<BreakPower>() ? 1 : 0;
}
