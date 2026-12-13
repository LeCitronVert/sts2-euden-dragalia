using MegaCrit.Sts2.Core.Entities.Creatures;

namespace EudenThePrince.EudenThePrinceCode.Powers;

public class ParalysedPunisherPower : PunisherPower
{
    protected override int Count(Creature target) => target.HasPower<ParalysisPower>() ? 1 : 0;
}
