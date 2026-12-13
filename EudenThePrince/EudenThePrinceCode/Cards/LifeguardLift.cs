using EudenThePrince.EudenThePrinceCode.Extensions;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class LifeguardLift() : EudenThePrinceCard(2, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string ReductionVar = "Reduction";

    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(ReductionVar, 1m), new BlockVar(7m, ValueProp.Move), new PowerVar<LifeShieldPower>(7m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<LifeShieldPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        if (Debuffs.Reducible(Owner.Creature).MaxBy(debuff => Math.Abs(debuff.Amount)) is { } highest)
            await Debuffs.Reduce(choiceContext, highest, DynamicVars[ReductionVar].BaseValue, this);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        await PowerCmd.Apply<LifeShieldPower>(choiceContext, Owner.Creature, DynamicVars[nameof(LifeShieldPower)].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
        DynamicVars[nameof(LifeShieldPower)].UpgradeValueBy(2m);
    }
}
