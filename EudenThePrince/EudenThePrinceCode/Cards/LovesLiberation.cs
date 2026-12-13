using EudenThePrince.EudenThePrinceCode.Extensions;
using EudenThePrince.EudenThePrinceCode.Overdrive;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>The first hit, then the check, the Break and the other hits: these get the Break's bonus.</summary>
public class LovesLiberation() : EudenThePrinceCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    private const string StacksVar = "Stacks";
    private const string HitsVar = "ExtraHits";
    /// <summary>Her animation's arrow, twice as fast once the condition is met.</summary>
    private const float FastHitDelay = 0.5f;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(24m, ValueProp.Move), new DynamicVar(StacksVar, 100m), new DynamicVar(HitsVar, 4m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BreakPower>()];

    protected override bool ShouldGlowGoldInternal => IsReady;

    // The other artwork while it would do everything it can. Cards in combat ask for it again whenever something changes
    public override string CustomPortraitPath => IsReady ? "loves_liberation_2.png".BigCardImagePath() : base.CustomPortraitPath;
    public override string PortraitPath => IsReady ? "loves_liberation_2.png".CardImagePath() : base.PortraitPath;

    private bool IsReady => IsMutable && (CombatState?.HittableEnemies.Any(HasEnoughDebuffs) ?? false);

    private bool HasEnoughDebuffs(Creature enemy) => Debuffs.Stacks(enemy) >= DynamicVars[StacksVar].BaseValue;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var target = cardPlay.Target;
        var damage = DynamicVars.Damage.BaseValue;
        await DamageCmd.Attack(damage).FromCard(this, cardPlay).Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        if (target.IsDead || !HasEnoughDebuffs(target)) return;

        LoveAura.Show(Owner.Creature);
        try
        {
            await OverdriveGauges.ForceBreak(choiceContext, target, Owner.Creature);
            var attack = DamageCmd.Attack(damage).WithHitCount(DynamicVars[HitsVar].IntValue).FromCard(this, cardPlay).Targeting(target)
                .WithHitFx("vfx/vfx_attack_slash");
            await AttackAnimations.WithNamedAnim(attack, Owner.Creature, "loves_liberation_fast", FastHitDelay).Execute(choiceContext);
        }
        finally
        {
            LoveAura.Remove(Owner.Creature);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6m);
}
