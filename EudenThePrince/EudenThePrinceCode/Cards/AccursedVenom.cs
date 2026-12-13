using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Zodiark's Dragon Ultimate: applied once more for each half of the Shapeshift Gauge left.</summary>
[Pool(typeof(TokenCardPool))]
public class AccursedVenom() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Token, TargetType.AllEnemies)
{
    private const string TimesVar = "CalculatedTimes";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<PoisonPower>(3m),
        new CalculationBaseVar(1m),
        new CalculationExtraVar(1m),
        new CalculatedVar(TimesVar).WithMultiplier(static (card, _) => Shapeshifting.GaugeHalvesLeft(card.Owner)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<PoisonPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        var times = (int)((CalculatedVar)DynamicVars[TimesVar]).Calculate(null);
        await AttackAnimations.PlaySkill(Owner.Creature, "ultimate", 0.55f);
        for (var i = 0; i < times; i++)
            await PowerCmd.Apply<PoisonPower>(choiceContext, combat.HittableEnemies.ToList(), DynamicVars[nameof(PoisonPower)].BaseValue,
                Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars[nameof(PoisonPower)].UpgradeValueBy(1m);
}
