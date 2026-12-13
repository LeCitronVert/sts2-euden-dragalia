using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

using EudenThePrince.EudenThePrinceCode.Dragons;

namespace EudenThePrince.EudenThePrinceCode.Overdrive;

/// <summary>
/// Force Strike: an Attack that reveals the enemy's Overdrive Gauge and drains it X times as much
/// (<see cref="OverdriveGauges"/>). Several of them multiply each other.
/// </summary>
public static class ForceStrikes
{
    /// <summary>The card's own Force Strike and the ones it's granted. 1 when there's none.</summary>
    public static decimal Multiplier(CardModel? card)
    {
        if (card is not { Type: CardType.Attack }) return 1m;
        return (card as IForceStrike)?.ForceStrike * Granted(card) ?? Granted(card);
    }

    /// <summary>The ones its owner's powers and Sigils grant it. 1 when there's none.</summary>
    public static decimal Granted(CardModel card) =>
        card.Owner.Creature.Powers.OfType<IForceStrike>().Select(power => power.ForceStrike)
            .Concat(Shapeshifting.ActiveSigils(card.Owner).Select(angel => angel.SigilForceStrike))
            .Aggregate(1m, (total, forceStrike) => total * forceStrike);
}
