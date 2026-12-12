using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>
/// Given by every Dragon with its own two cards, to revert early. Retained, like them. The reverting itself is in
/// <see cref="Shapeshifting.AfterCardPlayed"/>, once the card is done being played (it leaves combat too).
/// </summary>
[Pool(typeof(TokenCardPool))]
public class CancelShapeshift() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;
    public override int MaxUpgradeLevel => 0;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ShapeshiftedPower>()];
}
