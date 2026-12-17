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

/// <summary>The first of Elysium's Dragon Ultimates. Doesn't hit, but counts as an Attack.</summary>
[Pool(typeof(TokenCardPool))]
public class HolyOppression() : EudenThePrinceCard(0, CardType.Attack, CardRarity.Token, TargetType.Self)
{
    private const string MultiplierVar = "Multiplier";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(MultiplierVar, 1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GaugeShredderPower>(), HoverTipFactory.FromPower<GaugePunisherPower>(), HoverTipFactory.FromPower<BreakPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var creature = Owner.Creature;
        var amount = creature.GetPowerAmount<ShapeshiftedPower>() * DynamicVars[MultiplierVar].BaseValue;
        await AttackAnimations.PlayAttack(creature, "holy_oppression", 0.65f);
        if (amount <= 0m) return;
        await PowerCmd.Apply<GaugeShredderPower>(choiceContext, creature, amount, creature, this);
        await PowerCmd.Apply<GaugePunisherPower>(choiceContext, creature, amount, creature, this);
        await PowerCmd.Apply<HolyOppressionPower>(choiceContext, creature, amount, creature, this);
    }

    protected override void OnUpgrade() => DynamicVars[MultiplierVar].UpgradeValueBy(1m);
}
