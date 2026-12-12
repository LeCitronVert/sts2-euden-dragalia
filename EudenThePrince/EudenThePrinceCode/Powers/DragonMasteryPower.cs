using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>X% more damage and Block from the owner's Dragon Ability and Dragon Ultimate cards.</summary>
public class DragonMasteryPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    private decimal Multiplier(CardModel? card) =>
        card != null && card.Owner.Creature == Owner && DragonKeywords.IsDragonSkill(card) ? 1m + Amount / 100m : 1m;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) => Multiplier(cardSource);

    public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props, CardModel? cardSource,
        CardPlay? cardPlay) => Multiplier(cardSource);
}
