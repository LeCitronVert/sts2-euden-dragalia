using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Once for each different debuff.</summary>
public class AfflictionPunisherPower : PunisherPower
{
    protected override int Count(Creature target) =>
        target.Powers.Where(power => power.TypeForCurrentAmount == PowerType.Debuff).Select(power => power.Id).Distinct().Count();
}
