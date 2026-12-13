using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>The other enemies take exactly what the first one did: their own modifiers don't count. Like the game's Omnislice.</summary>
public class CelestialPrayer() : EudenThePrinceCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10m, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        if (CombatState is not { } combat) return;
        var target = cardPlay.Target;

        // Both hits are the same attack
        await using var attack = await AttackCommand.CreateContextAsync(combat, choiceContext, cardPlay);
        await AttackAnimations.PlayAttack(Owner.Creature, "celestial_prayer", 0.35f);
        VfxCmd.PlayOnCreatureCenter(target, "vfx/vfx_attack_slash");
        var results = (await CreatureCmd.Damage(choiceContext, target, DynamicVars.Damage.BaseValue, ValueProp.Move, this, cardPlay)).ToList();
        attack.AddHit(results);
        if (results.FirstOrDefault() is not { } result) return;

        var others = combat.GetOpponentsOf(Owner.Creature).Where(enemy => enemy != target && enemy.IsHittable).ToList();
        if (others.Count == 0) return;
        foreach (var enemy in others) VfxCmd.PlayOnCreatureCenter(enemy, "vfx/vfx_attack_slash");
        var damage = result.TotalDamage + result.OverkillDamage;
#if STS2_BETA
        attack.AddHit(await CreatureCmd.Damage(choiceContext, others, damage, ValueProp.Move, Owner.Creature, this, cardPlay,
            ModifyDamageHookType.Cap));
#else
        attack.AddHit(await CreatureCmd.Damage(choiceContext, others, damage, ValueProp.Unpowered | ValueProp.Move, Owner.Creature,
            this, cardPlay));
#endif
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}
