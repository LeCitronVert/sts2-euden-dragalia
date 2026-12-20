using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Code 04.</summary>
public class LimitBreaker() : EudenThePrinceCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string GaugeShredderVar = "GaugeShredder";
    private const string AttacksVar = "Attacks";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GaugeShredderPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new HpLossVar(2m), new DynamicVar(GaugeShredderVar, 100m), new ExtraDamageVar(2m), new DynamicVar(AttacksVar, 3m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AttackAnimations.PlaySkill(Owner.Creature, "offense_buff", 0.25f);
        await CreatureCmd.Damage(choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);
        var power = await PowerCmd.Apply<LimitBreakerPower>(choiceContext, Owner.Creature, DynamicVars[AttacksVar].BaseValue, Owner.Creature, this);
        power?.SetBonus(DynamicVars[GaugeShredderVar].BaseValue, DynamicVars.ExtraDamage.BaseValue);
    }

    protected override void OnUpgrade() => DynamicVars.ExtraDamage.UpgradeValueBy(2m);
}
