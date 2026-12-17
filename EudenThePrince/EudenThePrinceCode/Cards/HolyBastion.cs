using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>The second of Elysium's Dragon Ultimates.</summary>
[Pool(typeof(TokenCardPool))]
public class HolyBastion() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    private const string LifeShieldVar = "CalculatedLifeShield";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0m),
        new CalculationExtraVar(1m),
        new CalculatedVar(LifeShieldVar).WithMultiplier(static (card, _) =>
            card.Owner.Creature.GetPowerAmount<GaugeShredderPower>() + card.Owner.Creature.GetPowerAmount<GaugePunisherPower>()),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<LifeShieldPower>(), HoverTipFactory.FromPower<GaugeShredderPower>(), HoverTipFactory.FromPower<GaugePunisherPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var lifeShield = ((CalculatedVar)DynamicVars[LifeShieldVar]).Calculate(null);
        await AttackAnimations.PlaySkill(Owner.Creature, "ultimate", 0.8f);
        if (lifeShield > 0m) await PowerCmd.Apply<LifeShieldPower>(choiceContext, Owner.Creature, lifeShield, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationExtra.UpgradeValueBy(1m);
}
