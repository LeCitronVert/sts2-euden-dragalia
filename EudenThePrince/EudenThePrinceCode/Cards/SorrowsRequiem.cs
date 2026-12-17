using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class SorrowsRequiem() : EudenThePrinceCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new HpLossVar(3m), new PowerVar<RegenPower>(3m), new PowerVar<LifeShieldPower>(6m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<RegenPower>(), HoverTipFactory.FromPower<LifeShieldPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AttackAnimations.PlaySkill(Owner.Creature, "sorrows_requiem", 0.9f);
        await CreatureCmd.Damage(choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);
        await PowerCmd.Apply<RegenPower>(choiceContext, Owner.Creature, DynamicVars[nameof(RegenPower)].BaseValue, Owner.Creature, this);
        await PowerCmd.Apply<LifeShieldPower>(choiceContext, Owner.Creature, DynamicVars[nameof(LifeShieldPower)].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars[nameof(LifeShieldPower)].UpgradeValueBy(3m);
}
