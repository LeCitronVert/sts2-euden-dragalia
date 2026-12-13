using MegaCrit.Sts2.Core.Entities.Creatures;

namespace EudenThePrince.EudenThePrinceCode.Powers;

public class BurningPunisherPower : PunisherPower
{
    protected override int Count(Creature target) => target.HasPower<BurnPower>() ? 1 : 0;
}
