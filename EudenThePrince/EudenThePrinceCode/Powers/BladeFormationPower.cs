using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>The owner's next Attacks are played once more. Kept between turns.</summary>
public class BladeFormationPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Type == CardType.Attack && card.Owner.Creature == Owner ? playCount + 1 : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card) => PowerCmd.Decrement(this);
}
