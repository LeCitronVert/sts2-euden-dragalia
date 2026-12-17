using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class DragonsClaw() : EudenThePrinceCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    private const string HitsVar = "HitCount";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(4m, ValueProp.Move), new DynamicVar(HitsVar, 3m), new PowerVar<DragonHastePower>(25m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DragonHastePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(DynamicVars[HitsVar].IntValue)
            .FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        var hits = attack.Results.SelectMany(results => results).Count(result => result.UnblockedDamage > 0);
        if (hits > 0)
            await PowerCmd.Apply<DragonHastePower>(choiceContext, Owner.Creature,
                hits * DynamicVars[nameof(DragonHastePower)].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars[HitsVar].UpgradeValueBy(1m);
}
