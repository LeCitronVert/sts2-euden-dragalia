using EudenThePrince.EudenThePrinceCode.Extensions;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Once for each different debuff.</summary>
public class AfflictionPunisherPower : PunisherPower
{
    protected override int Count(Creature target) => Debuffs.Unique(target);
}
