using EudenThePrince.EudenThePrinceCode.Powers;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>An intent doesn't know whose it is: while the game writes an enemy's, the hits it lost (<see cref="RavensRidiculePower"/>) are left out.</summary>
[HarmonyPatch]
public static class IntendedHitsPatch
{
    private static Creature? _owner;

    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.Method(typeof(MultiAttackIntent), nameof(MultiAttackIntent.GetTotalDamage)),
        AccessTools.Method(typeof(MultiAttackIntent), nameof(MultiAttackIntent.GetIntentLabel)),
        AccessTools.Method(typeof(AttackIntent), "GetIntentDescription"),
    ];

    [HarmonyPrefix]
    public static void Prefix(Creature owner, out Creature? __state) => (__state, _owner) = (_owner, owner);

    [HarmonyFinalizer]
    public static void Finalizer(Creature? __state) => _owner = __state;

    public static int HitsShown(int hits) => _owner is { } owner ? RavensRidiculePower.HitsLeft(owner, hits) : hits;
}
