using HarmonyLib;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>See <see cref="IntendedHitsPatch"/>.</summary>
[HarmonyPatch(typeof(MultiAttackIntent), nameof(MultiAttackIntent.Repeats), MethodType.Getter)]
public static class IntendedHitCountPatch
{
    [HarmonyPostfix]
    public static void Postfix(ref int __result) => __result = IntendedHitsPatch.HitsShown(__result);
}
