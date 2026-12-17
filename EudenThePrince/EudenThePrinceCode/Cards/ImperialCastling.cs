using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class ImperialCastling() : EudenThePrinceCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<ParalysisPower>(3m), new PowerVar<BurnPower>(3m), new PowerVar<PoisonPower>(3m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ParalysisPower>(), HoverTipFactory.FromPower<BurnPower>(), HoverTipFactory.FromPower<PoisonPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await AttackAnimations.PlaySkill(Owner.Creature, "imperial_castling", 0.9f);
        await PowerCmd.Apply<ParalysisPower>(choiceContext, cardPlay.Target, DynamicVars[nameof(ParalysisPower)].BaseValue,
            Owner.Creature, this);
        await PowerCmd.Apply<BurnPower>(choiceContext, cardPlay.Target, DynamicVars[nameof(BurnPower)].BaseValue,
            Owner.Creature, this);
        await PowerCmd.Apply<PoisonPower>(choiceContext, cardPlay.Target, DynamicVars[nameof(PoisonPower)].BaseValue,
            Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[nameof(ParalysisPower)].UpgradeValueBy(2m);
        DynamicVars[nameof(BurnPower)].UpgradeValueBy(2m);
        DynamicVars[nameof(PoisonPower)].UpgradeValueBy(2m);
    }
}
