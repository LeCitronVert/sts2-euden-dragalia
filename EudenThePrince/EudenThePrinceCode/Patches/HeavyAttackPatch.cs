using EudenThePrince.EudenThePrinceCode.Visuals;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>
/// The game's heavy attacks (Perfected Strike, Bludgeon…) ask the Ironclad's class for their animation, which is the
/// normal one for anybody else. The Prince has his own (see <see cref="AttackAnimations"/>).
/// </summary>
[HarmonyPatch(typeof(Ironclad))]
public static class HeavyAttackPatch
{
    [HarmonyPostfix, HarmonyPatch(nameof(Ironclad.GetHeavyAnimIfApplicable))]
    public static void Animation(CharacterModel character, ref string __result)
    {
        if (character is Character.EudenThePrince) __result = AttackAnimations.Heavy;
    }

    [HarmonyPostfix, HarmonyPatch(nameof(Ironclad.GetHeavyAttackDelayIfApplicable))]
    public static void Delay(CharacterModel character, ref float __result)
    {
        if (character is Character.EudenThePrince) __result = AttackAnimations.HeavyDelay;
    }
}
