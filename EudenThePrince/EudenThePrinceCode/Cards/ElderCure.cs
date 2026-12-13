using EudenThePrince.EudenThePrinceCode.Extensions;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class ElderCure() : EudenThePrinceCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string ReductionVar = "Reduction";

    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(8m, ValueProp.Move), new DynamicVar(ReductionVar, 1m), new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var creature = Owner.Creature;
        await AttackAnimations.PlaySkill(creature, "elder_cure", 0.9f);
        await CreatureCmd.GainBlock(creature, DynamicVars.Block, cardPlay);

        foreach (var debuff in Debuffs.Reducible(creature))
        {
            // Another one may have taken it away
            if (creature.Powers.Contains(debuff)) await Debuffs.Reduce(choiceContext, debuff, DynamicVars[ReductionVar].BaseValue, this);
        }
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
        DynamicVars[ReductionVar].UpgradeValueBy(1m);
    }
}
