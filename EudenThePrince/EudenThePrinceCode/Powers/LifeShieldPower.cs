using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// Takes the HP loss instead of its owner, until it's used up. Kept between turns. Comes after the other effects that reduce
/// HP loss, and before the Shapeshift Gauge. Also shown on the health bar (<see cref="Visuals.LifeShieldBar"/>).
/// </summary>
public class LifeShieldPower : EudenThePrincePower
{
    /// <summary>What it takes from the current hit: the game asks first, then says it applied it.</summary>
    private int _absorbed;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

#if STS2_BETA
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource)
#endif
    {
        if (target != Owner || ForecastScope.IsOpen) return amount;
        // Only whole HP are lost
        var absorbed = (int)Math.Min(Math.Max(amount, 0m), Amount);
#if STS2_BETA
        if (timing == DamagePreviewTiming.None)
#endif
            _absorbed = absorbed;
        return amount - absorbed;
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        var absorbed = _absorbed;
        _absorbed = 0;
        if (absorbed > 0) await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), this, -absorbed, null, null);
    }
}
