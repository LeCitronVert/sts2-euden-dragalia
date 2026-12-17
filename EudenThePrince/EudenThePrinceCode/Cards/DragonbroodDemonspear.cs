using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>More damage, and Dragon Haste, for each of Burn, Poison and Paralysis the enemy has.</summary>
public class DragonbroodDemonspear() : EudenThePrinceCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(3m),
        new ExtraDamageVar(3m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (_, target) => Afflictions(target)),
        new PowerVar<DragonHastePower>(10m),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BurnPower>(), HoverTipFactory.FromPower<PoisonPower>(), HoverTipFactory.FromPower<ParalysisPower>(), HoverTipFactory.FromPower<DragonHastePower>()];

    private static int Afflictions(Creature? target) =>
        target == null ? 0
        : (target.HasPower<BurnPower>() ? 1 : 0) + (target.HasPower<PoisonPower>() ? 1 : 0) + (target.HasPower<ParalysisPower>() ? 1 : 0);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        // Before the hit, which may kill the enemy
        var afflictions = Afflictions(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        if (afflictions > 0)
            await PowerCmd.Apply<DragonHastePower>(choiceContext, Owner.Creature,
                afflictions * DynamicVars[nameof(DragonHastePower)].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(1m);
        DynamicVars.ExtraDamage.UpgradeValueBy(1m);
    }
}
