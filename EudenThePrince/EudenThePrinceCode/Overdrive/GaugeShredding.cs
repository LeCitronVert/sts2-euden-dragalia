using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Extensions;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Overdrive;

/// <summary>
/// Gauge Shredder: damage that drains the enemy's Overdrive Gauge X% faster, and reveals it if it's the Prince's
/// (<see cref="OverdriveGauges"/>). All of it adds up: <see cref="GaugeShredderPower"/>, the Attack's own, and what's given to it.
/// </summary>
public static class GaugeShredding
{
    /// <summary>For a hit of this creature's on this enemy, in %.</summary>
    public static decimal Of(Creature ally, CardModel? card, Creature enemy)
    {
        decimal total = ally.GetPowerAmount<GaugeShredderPower>();
        if (card is { Type: CardType.Attack }) total += Granted(card, enemy) + ((card as IGaugeShredder)?.GaugeShredder ?? 0m);
        return total;
    }

    /// <summary>Whether this Attack has some that isn't its own, against this enemy if there's one.</summary>
    public static bool IsGranted(CardModel card, Creature? enemy) =>
        card.Owner.Creature.GetPowerAmount<GaugeShredderPower>() > 0 || Granted(card, enemy) > 0m;

    /// <summary>What its owner's other powers and Sigils give an Attack.</summary>
    private static decimal Granted(CardModel card, Creature? enemy) =>
        card.Owner.Creature.Powers.OfType<IGaugeShredder>().Sum(power => power.GaugeShredder)
        + (enemy == null ? 0m : card.Owner.Creature.GetPowerAmount<ForceStrikeUpPower>() * Debuffs.Unique(enemy))
        + Shapeshifting.ActiveSigils(card.Owner).Sum(angel => angel.SigilGaugeShredder);
}
