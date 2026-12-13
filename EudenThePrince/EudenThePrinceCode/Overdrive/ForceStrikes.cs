using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

using EudenThePrince.EudenThePrinceCode.Dragons;

namespace EudenThePrince.EudenThePrinceCode.Overdrive;

/// <summary>
/// Force Strike: an Attack that drains the enemy's Overdrive Gauge X times as much, and reveals it if it's the Prince's
/// (<see cref="OverdriveGauges"/>). Several of them add up: 3x and 2x make 4x.
/// </summary>
public static class ForceStrikes
{
    /// <summary>The card's own Force Strike and the ones it's granted. 1 when there's none.</summary>
    public static decimal Multiplier(CardModel? card)
    {
        if (card is not { Type: CardType.Attack }) return 1m;
        return Granted(card) + ((card as IForceStrike)?.ForceStrike ?? 1m) - 1m;
    }

    /// <summary>The ones its owner's powers and Sigils grant it. 1 when there's none.</summary>
    public static decimal Granted(CardModel card) =>
        card.Owner.Creature.Powers.OfType<IForceStrike>().Select(power => power.ForceStrike)
            .Concat(Shapeshifting.ActiveSigils(card.Owner).Select(angel => angel.SigilForceStrike))
            .Aggregate(1m, (total, forceStrike) => total + forceStrike - 1m);
}
