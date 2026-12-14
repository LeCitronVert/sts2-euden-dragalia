using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace EudenThePrince.EudenThePrinceCode.Enums;

/// <summary>The Prince's other keywords. Both are written in the descriptions.</summary>
public static class PrinceKeywords
{
    /// <summary>See <see cref="Overdrive.ForceStrikes"/>.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword ForceStrike;

    /// <summary>See <see cref="Wyrmprints.WyrmprintCard"/>.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Wyrmprint;
}
