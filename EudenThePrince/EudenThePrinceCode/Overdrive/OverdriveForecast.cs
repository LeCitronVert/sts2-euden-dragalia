using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
#if !STS2_BETA
using MegaCrit.Sts2.Core.Models.Cards;
#endif
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Overdrive;

/// <summary>
/// What an Attack would do to an enemy's Overdrive Gauge if it was played now: what's left of it, and whether it Breaks.
/// The hits are counted one by one, as their damage and their number are written on the card: what a card only works out
/// while it's played isn't known.
/// </summary>
public readonly record struct OverdriveForecast(decimal Left, bool Breaks)
{
#if !STS2_BETA
    /// <summary>They hit twice without a variable that says so.</summary>
    private static readonly HashSet<Type> HitTwice =
    [
        typeof(AstralPulse), typeof(DaggerSpray), typeof(Maul), typeof(Refract), typeof(RipAndTear), typeof(Thrash),
        typeof(TwinStrike), typeof(Uproar),
    ];
#endif

    /// <summary>Null when the gauge isn't revealed, or the card wouldn't change it.</summary>
    public static OverdriveForecast? Of(CardModel card, Creature enemy)
    {
        if (card is not { Type: CardType.Attack, CombatState: { } combat } || enemy.IsDead || enemy.HasPower<BreakPower>()) return null;
        if (OverdriveGauges.Of(enemy) is not { } gauge) return null;
        if (DamageOf(card, enemy) is not var (baseDamage, props, dealer) || dealer == null || !props.IsPoweredAttack()) return null;

        var runState = card.Owner.RunState;
        var damage = Math.Floor(Hook.ModifyDamage(runState, combat, enemy, dealer, baseDamage, props, card, null,
            ModifyDamageHookType.All, CardPreviewMode.Normal, out _));
        var takesNoHp = card.Owner.Creature.HasPower<DarkDementiaPower>();

        decimal left = gauge.Value, block = enemy.Block, hp = enemy.CurrentHp;
        for (var hits = HitsOf(card, enemy); hits > 0 && left > 0m; hits--)
        {
            var blocked = props.HasFlag(ValueProp.Unblockable) ? 0m : Math.Min(block, damage);
            block -= blocked;
            var hpLost = HpLoss(damage - blocked);
            if (!takesNoHp) hp -= hpLost;
            // A dead enemy's gauge doesn't matter any more
            if (hp <= 0m) break;
            left = Math.Max(0m, left - OverdriveGauges.Drain(enemy, card.Owner.Creature, card, hpLost, blocked));
        }
        return left < gauge.Value ? new OverdriveForecast(left, left <= 0m) : null;

        decimal HpLoss(decimal amount)
        {
            using (new ForecastScope())
            {
                return Math.Max(0m, Math.Floor(Hook.ModifyHpLost(runState, combat, enemy, amount, props, dealer, card,
#if STS2_BETA
                    DamagePreviewTiming.Immediate,
#endif
                    HpLossHookPhase.All, out _)));
            }
        }
    }

    /// <summary>The damage of one hit before anything changes it, and who deals it.</summary>
    public static (decimal Amount, ValueProp Props, Creature? Dealer)? DamageOf(CardModel card, Creature? enemy)
    {
        var vars = card.DynamicVars;
        var owner = card.Owner;
        if (vars.TryGetValue(CalculatedDamageVar.defaultName, out var calculated) && calculated is CalculatedDamageVar total)
            return (total.Calculate(enemy), total.Props, total.IsFromOsty ? owner.Osty : owner.Creature);
        if (vars.TryGetValue(DamageVar.defaultName, out var damage) && damage is DamageVar own)
            return (own.BaseValue, own.Props, owner.Creature);
        if (vars.TryGetValue(OstyDamageVar.defaultName, out var ostyDamage) && ostyDamage is OstyDamageVar ostys)
            return (ostys.BaseValue, ostys.Props, owner.Osty);
        return null;
    }

    /// <summary>All the hits on an enemy, replays included.</summary>
    private static int HitsOf(CardModel card, Creature enemy)
    {
        var combat = card.CombatState!;
        var vars = card.DynamicVars;
        int hits;
        if (vars.TryGetValue("CalculatedHits", out var calculated) && calculated is CalculatedVar total)
            hits = (int)total.Calculate(enemy);
        else if (vars.TryGetValue("HitCount", out var count) || vars.TryGetValue("Repeat", out count))
            hits = count.IntValue;
        else if (card.EnergyCost.CostsX)
            hits = Hook.ModifyXValue(combat, card, card.Owner.PlayerCombatState?.Energy ?? 0);
        else if (card.HasStarCostX)
            hits = Hook.ModifyXValue(combat, card, card.Owner.PlayerCombatState?.Stars ?? 0);
#if !STS2_BETA
        else if (HitTwice.Contains(card.GetType()))
            hits = 2;
#endif
        else
            hits = 1;

        hits = (int)Hook.ModifyAttackHitCount(combat, DamageCmd.Attack(0m).FromCard(card, null), hits);
        return hits * Hook.ModifyCardPlayCount(combat, card, card.GetEnchantedReplayCount() + 1, enemy, out _);
    }
}
