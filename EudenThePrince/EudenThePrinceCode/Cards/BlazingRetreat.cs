using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class BlazingRetreat() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    private const string ShieldVar = "CalculatedShield";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    public override bool GainsBlock => !IsUpgraded;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0m),
        new CalculationExtraVar(1m),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier(static (card, _) => BurnOnEnemies(card)),
        new CalculatedVar(ShieldVar).WithMultiplier(static (card, _) => BurnOnEnemies(card)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => IsUpgraded
        ? [HoverTipFactory.FromPower<BurnPower>(), HoverTipFactory.FromPower<LifeShieldPower>()]
        : [HoverTipFactory.FromPower<BurnPower>()];

    private static decimal BurnOnEnemies(CardModel card) =>
        card.CombatState?.HittableEnemies.Sum(enemy => enemy.GetPowerAmount<BurnPower>()) ?? 0m;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var creature = Owner.Creature;
        await AttackAnimations.PlaySkill(creature, "blazing_retreat", 0.3f);
        if (IsUpgraded)
        {
            var shield = ((CalculatedVar)DynamicVars[ShieldVar]).Calculate(null);
            if (shield > 0m) await PowerCmd.Apply<LifeShieldPower>(choiceContext, creature, shield, creature, this);
            return;
        }
        var block = DynamicVars.CalculatedBlock;
        await CreatureCmd.GainBlock(creature, block.Calculate(null), block.Props, cardPlay);
    }

    protected override void OnUpgrade()
    {
        // Life Shield instead of Block
    }
}
