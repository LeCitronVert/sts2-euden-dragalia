using BaseLib.Hooks;
using Godot;
using EudenThePrince.EudenThePrinceCode.Extensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// Each time its owner hits with an attack, it takes that much damage, then loses 1 Burn. A hit on several creatures counts
/// once (see <see cref="Patches.BurnPatch"/>). Its attacks are also weaker, whatever the amount.
/// </summary>
public class BurnPower : EudenThePrincePower
{
    private static readonly Color ForecastColor = new("5a000c");
    /// <summary>The HP number's, when Burn is about to kill: the forecast's own is too dark to read.</summary>
    private static readonly Color LethalLabelColor = new("ff5a4a");

    /// <summary>What each hit loses, like with lost Strength.</summary>
    private const decimal DamageReduction = 2m;

    /// <summary>How many times its owner already hit during its own current turn.</summary>
    private int _hitsThisTurn;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) => dealer == Owner && props.IsPoweredAttack() ? -DamageReduction : 0m;

    public async Task AfterHit(PlayerChoiceContext choiceContext)
    {
        if (Owner.CombatState?.CurrentSide == Owner.Side) _hitsThisTurn++;
        Flash();
        await CreatureCmd.Damage(choiceContext, Owner, Amount, ValueProp.Unpowered, null, null, null);
        if (Owner.IsAlive) await PowerCmd.Decrement(this);
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == Owner.Side) _hitsThisTurn = 0;
        return Task.CompletedTask;
    }

    /// <summary>
    /// The HP its owner will lose, on its health bar: from all the hits an enemy intends this turn, or from the next one when
    /// it intends none. A player's is always for their next hit.
    /// </summary>
    public override IEnumerable<HealthBarForecastSegment> GetHealthBarForecastSegments(HealthBarForecastContext context)
    {
        // Shapeshifted, the gauge takes the damage
        if (Owner.CombatState == null || Owner.HasPower<ShapeshiftedPower>()) return [];
        var intendedHits = Owner.Monster is { } monster
            ? monster.NextMove.Intents.OfType<AttackIntent>().Sum(intent => IntendedAttacks.HitsOf(Owner, intent)) - _hitsThisTurn
            : 0;
        return
        [
            new HealthBarForecastSegment(ForecastDamage(Owner.CombatState, Math.Max(intendedHits, 1)), LethalLabelColor,
                HealthBarForecastDirection.FromRight, order: 0, overlayMaterial: null, overlaySelfModulate: ForecastColor)
            {
                // An enemy that isn't about to attack isn't about to die from it
                AffectsHpLabel = Owner.Monster == null || intendedHits > 0
            }
        ];
    }

    /// <summary>The HP loss from its owner's next hits.</summary>
    private int ForecastDamage(ICombatState combat, int hits)
    {
        var isItsTurn = combat.CurrentSide == Owner.Side;
        // Its Block goes away before it attacks, unless something keeps it
        decimal block = isItsTurn || !Hook.ShouldClearBlock(combat, Owner, out _) ? Owner.Block : 0;
        var total = 0;
        for (var i = 0; i < Math.Min(hits, Amount); i++)
        {
            var damage = Hook.ModifyDamage(combat.RunState, combat, Owner, null, Amount - i, ValueProp.Unpowered, null, null,
                ModifyDamageHookType.All, CardPreviewMode.None, out _);
            var blocked = Math.Min(block, damage);
            block -= blocked;
            total += (int)Hook.ModifyHpLost(combat.RunState, combat, Owner, damage - blocked, ValueProp.Unpowered, null, null,
#if STS2_BETA
                isItsTurn ? DamagePreviewTiming.Immediate : DamagePreviewTiming.Poison,
#endif
                HpLossHookPhase.All, out _);
        }
        return total;
    }
}
