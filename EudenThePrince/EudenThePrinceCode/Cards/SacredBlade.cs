using EudenThePrince.EudenThePrinceCode.Overdrive;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class SacredBlade() : EudenThePrinceCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy), IGaugeShredder
{
    private const string GaugeShredderVar = "GaugeShredder";

    public decimal GaugeShredder => DynamicVars[GaugeShredderVar].BaseValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8m, ValueProp.Move), new PowerVar<ParalysisPower>(1m), new DynamicVar(GaugeShredderVar, 100m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<GaugeShredderPower>(), HoverTipFactory.FromPower<ParalysisPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        if (cardPlay.Target.IsAlive)
            await PowerCmd.Apply<ParalysisPower>(choiceContext, cardPlay.Target, DynamicVars[nameof(ParalysisPower)].BaseValue,
                Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars[nameof(ParalysisPower)].UpgradeValueBy(1m);
        DynamicVars[GaugeShredderVar].UpgradeValueBy(100m);
    }
}
