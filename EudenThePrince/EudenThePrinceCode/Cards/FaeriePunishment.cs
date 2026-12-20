using EudenThePrince.EudenThePrinceCode.Overdrive;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class FaeriePunishment() : EudenThePrinceCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy), IGaugeShredder
{
    private const string GaugeShredderVar = "GaugeShredder";
    private const string HitsVar = "HitCount";

    public decimal GaugeShredder => DynamicVars[GaugeShredderVar].BaseValue;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GaugeShredderPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(1m, ValueProp.Move), new DynamicVar(HitsVar, 5m), new DynamicVar(GaugeShredderVar, 100m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(DynamicVars[HitsVar].IntValue)
            .FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[HitsVar].UpgradeValueBy(1m);
        DynamicVars[GaugeShredderVar].UpgradeValueBy(50m);
    }
}
