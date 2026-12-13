using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Gold Fafnir's Dragon Ultimate: +1% healing for each 1% left in the Shapeshift Gauge.</summary>
[Pool(typeof(TokenCardPool))]
public class GoldHeal() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    private const string HealVar = "CalculatedHeal";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;
    public override int MaxUpgradeLevel => 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(10m),
        new CalculationExtraVar(10m), // What a full gauge adds
        new CalculatedVar(HealVar).WithMultiplier(static (card, _) => Shapeshifting.GaugeLeft(card.Owner)),
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var hp = Math.Floor(((CalculatedVar)DynamicVars[HealVar]).Calculate(null));
        await AttackAnimations.PlaySkill(Owner.Creature, "ultimate", 0.35f);
        await CreatureCmd.Heal(Owner.Creature, hp);
    }
}
