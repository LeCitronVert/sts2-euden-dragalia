using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class LightstreamShot() : EudenThePrinceCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    private const string HitsVar = "HitCount";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(1m, ValueProp.Move), new PowerVar<ParalysisPower>(1m), new DynamicVar(HitsVar, 3m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ParalysisPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        var hits = 0;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(DynamicVars[HitsVar].IntValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(combat)
            .WithHitFx("vfx/vfx_attack_slash")
            // Each hit's Paralysis is there for the next one
            .BeforeDamage(async () =>
            {
                if (hits++ > 0) await Paralyse(choiceContext, combat);
            })
            .Execute(choiceContext);
        if (hits > 0) await Paralyse(choiceContext, combat);
    }

    private Task Paralyse(PlayerChoiceContext choiceContext, ICombatState combat) =>
        PowerCmd.Apply<ParalysisPower>(choiceContext, combat.HittableEnemies.ToList(),
            DynamicVars[nameof(ParalysisPower)].BaseValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars[HitsVar].UpgradeValueBy(1m);
}
