using EudenThePrince.EudenThePrinceCode.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>
/// While Shapeshifted, HP loss drains the Shapeshift Gauge instead (1% per HP). What the gauge can't
/// take carries over to the HP, and may kill. Effects that kill outright, rather than taking HP, still kill.
/// The power then reverts the Prince by itself (<see cref="ShapeshiftedPower.AfterDamageReceived"/>).
/// </summary>
[HarmonyPatch]
public static class ShapeshiftHpPatch
{
    /// <summary>The game kills by making the creature lose all its HP, before its method's first pause.</summary>
    private static bool _killing;

    [HarmonyPrefix, HarmonyPatch(typeof(CreatureCmd), "KillWithoutCheckingWinCondition")]
    public static void BeforeKill() => _killing = true;

    [HarmonyFinalizer, HarmonyPatch(typeof(CreatureCmd), "KillWithoutCheckingWinCondition")]
    public static void AfterKill() => _killing = false;

    /// <summary>The gauge's part never gets to the game's method, which then takes the rest from the HP.</summary>
    [HarmonyPrefix, HarmonyPatch(typeof(Creature), nameof(Creature.LoseHpInternal))]
#if STS2_BETA
    public static void BeforeLoseHp(Creature __instance, ref decimal amount, bool dryRun, out int __state)
#else
    public static void BeforeLoseHp(Creature __instance, ref decimal amount, out int __state)
#endif
    {
        __state = 0;
        if (_killing || __instance.IsDead) return;
        if (__instance.GetPower<ShapeshiftedPower>() is not { Amount: > 0 } power) return;

        var lost = (int)Math.Clamp(amount, 0m, 999999999m);
        __state = Math.Min(lost, power.Amount);
        amount = lost - __state;
#if STS2_BETA
        if (dryRun) return;
#endif
        power.SetAmount(power.Amount - __state);
    }

    /// <summary>What the gauge lost counts as HP lost: the game asks first, then has that much lost.</summary>
    [HarmonyPostfix, HarmonyPatch(typeof(Creature), nameof(Creature.LoseHpInternal))]
#if STS2_BETA
    public static void AfterLoseHp(int __state, ref HpLossResult __result) => __result.hpLost += __state;
#else
    public static void AfterLoseHp(Creature __instance, ValueProp props, int __state, ref DamageResult __result)
    {
        if (__state == 0) return;
        __result = new DamageResult(__instance, props)
        {
            UnblockedDamage = __result.UnblockedDamage + __state,
            OverkillDamage = __result.OverkillDamage,
            WasTargetKilled = __result.WasTargetKilled,
        };
    }
#endif
}
