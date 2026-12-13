using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>
/// "CalculatedHits" for a card that also has a <see cref="CalculatedDamageVar"/>: the two would share CalculationBase, so this one
/// starts from "BaseHits".
/// </summary>
public class CalculatedHitsVar() : CalculatedVar("CalculatedHits")
{
    public const string BaseName = "BaseHits";

    protected override DynamicVar GetBaseVar() => ((CardModel)_owner!).DynamicVars[BaseName];
}
