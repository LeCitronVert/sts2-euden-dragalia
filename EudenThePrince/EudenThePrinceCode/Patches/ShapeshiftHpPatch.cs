using EudenThePrince.EudenThePrinceCode.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>
/// While Shapeshifted, HP loss drains the Shapeshift Gauge instead (1% per HP). The hit that empties it doesn't carry over
/// to the HP. Effects that kill outright, rather than taking HP, still kill.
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

    [HarmonyPrefix, HarmonyPatch(typeof(Creature), nameof(Creature.LoseHpInternal))]
#if STS2_BETA
    public static bool LoseHp(Creature __instance, decimal amount, bool dryRun, ref HpLossResult __result)
#else
    public static bool LoseHp(Creature __instance, decimal amount, ValueProp props, ref DamageResult __result)
#endif
    {
        if (_killing || __instance.IsDead) return true;
        if (__instance.GetPower<ShapeshiftedPower>() is not { Amount: > 0 } power) return true;

        var lost = (int)Math.Clamp(amount, 0m, 999999999m);
#if STS2_BETA
        if (!dryRun) power.SetAmount(Math.Max(power.Amount - lost, 0));
        __result = new HpLossResult { hpLost = lost, killed = false, overkillAmount = 0 };
#else
        power.SetAmount(Math.Max(power.Amount - lost, 0));
        __result = new DamageResult(__instance, props) { UnblockedDamage = lost };
#endif
        return false;
    }
}
