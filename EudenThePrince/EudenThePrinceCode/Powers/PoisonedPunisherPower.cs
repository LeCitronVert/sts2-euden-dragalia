using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

public class PoisonedPunisherPower : PunisherPower
{
    protected override int Count(Creature target) => target.HasPower<PoisonPower>() ? 1 : 0;
}
