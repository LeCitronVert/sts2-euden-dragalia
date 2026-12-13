using BaseLib.Patches.Content;
using EudenThePrince.EudenThePrinceCode.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Enums;

/// <summary>The dragons' keywords. What they do is in <see cref="Dragons.Shapeshifting"/>.</summary>
public static class DragonKeywords
{
    /// <summary>Costs part of the Shapeshift Gauge and returns to the hand. Written in the description, with its cost.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword DragonAbility;

    /// <summary>Costs the whole Shapeshift Gauge.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword DragonUltimate;

    /// <summary>Starts combat in the Dragon Pile, can only be shapeshifted into.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword Dragon;

    /// <summary>A Dragon's effect while its owner has enough Dragon Energy to shapeshift. Written in the description.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Pact;

    /// <summary>A Dragon with a Sigil. A deck can only have one of them.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword Angel;

    /// <summary>An Angel's effect while its owner has a whole gauge of Dragon Energy. Written in the description.</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Sigil;

    /// <summary>Cards that only exist while Shapeshifted.</summary>
    public static bool IsDragonSkill(CardModel card) =>
        card is CancelShapeshift || card.Keywords.Contains(DragonAbility) || card.Keywords.Contains(DragonUltimate);
}
