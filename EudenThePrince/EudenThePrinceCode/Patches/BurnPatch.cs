using EudenThePrince.EudenThePrinceCode.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>
/// Triggers <see cref="BurnPower"/> after each hit of an attack. The game's damage hooks run once per creature damaged, so
/// they'd trigger it several times for one hit on several players, or on a player and their pet.
/// </summary>
#if STS2_BETA
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage), typeof(PlayerChoiceContext), typeof(IEnumerable<DamageTargetData>),
    typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel), typeof(CardPlay), typeof(ModifyDamageHookType))]
#else
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage), typeof(PlayerChoiceContext), typeof(IEnumerable<Creature>),
    typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel), typeof(CardPlay))]
#endif
public static class BurnPatch
{
    [HarmonyPostfix]
    public static void Postfix(PlayerChoiceContext choiceContext, ValueProp props, Creature? dealer,
        ref Task<IEnumerable<DamageResult>> __result)
    {
        if (dealer != null && props.IsPoweredAttack()) __result = ThenBurn(__result, choiceContext, dealer);
    }

    private static async Task<IEnumerable<DamageResult>> ThenBurn(Task<IEnumerable<DamageResult>> hit,
        PlayerChoiceContext choiceContext, Creature dealer)
    {
        var results = await hit;
        if (!results.Any() || dealer.IsDead || CombatManager.Instance.IsOverOrEnding) return results;
        if (dealer.GetPower<BurnPower>() is not { } burn) return results;

        // As the game does around its own hooks
        choiceContext.PushModel(burn);
        await burn.AfterHit(choiceContext);
        choiceContext.PopModel(burn);
        return results;
    }
}
