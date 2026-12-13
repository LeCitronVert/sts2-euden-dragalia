using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>The amount is in %: 50 is a Force Strike of 1.5x.</summary>
public class ForceStrikeUp() : PrincePowerCard<ForceStrikeUpPower>(2, CardRarity.Uncommon, amount: 50m, upgrade: 50m)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [PrinceKeywords.ForceStrike];
}
