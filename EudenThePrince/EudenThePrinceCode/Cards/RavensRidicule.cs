using EudenThePrince.EudenThePrinceCode.Extensions;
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

/// <summary>Only Exhausts when it took hits from the enemy.</summary>
public class RavensRidicule() : EudenThePrinceCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const string HitsVar = "HitCount";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10m, ValueProp.Move), new DynamicVar(HitsVar, 2m), new PowerVar<RavensRidiculePower>(1m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    protected override bool ShouldGlowGoldInternal => CombatState?.HittableEnemies.Any(IsTargetOfRidicule) ?? false;

    private static bool IsTargetOfRidicule(Creature enemy) => IntendedAttacks.Hits(enemy) > 1;

    /// <summary>The game asks before the card is played.</summary>
    protected override CardLocation GetResultLocationForCardPlay()
    {
        if (CurrentTarget is { } target && IsTargetOfRidicule(target)) ExhaustOnNextPlay = true;
        return base.GetResultLocationForCardPlay();
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        // Before the hits: they may stun the enemy
        var isRidiculed = IsTargetOfRidicule(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(DynamicVars[HitsVar].IntValue)
            .FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        if (isRidiculed && cardPlay.Target.IsAlive)
            await PowerCmd.Apply<RavensRidiculePower>(choiceContext, cardPlay.Target, DynamicVars[nameof(RavensRidiculePower)].BaseValue,
                Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars[nameof(RavensRidiculePower)].UpgradeValueBy(1m);
}
