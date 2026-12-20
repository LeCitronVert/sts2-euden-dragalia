using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class DarkDementia() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    private const string GaugeShredderVar = "GaugeShredder";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GaugeShredderPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(GaugeShredderVar, 400m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AttackAnimations.PlaySkill(Owner.Creature, "offense_buff", 0.25f);
        var power = await PowerCmd.Apply<DarkDementiaPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        power?.SetGaugeShredder(DynamicVars[GaugeShredderVar].BaseValue);
    }

    protected override void OnUpgrade() => DynamicVars[GaugeShredderVar].UpgradeValueBy(200m);
}
