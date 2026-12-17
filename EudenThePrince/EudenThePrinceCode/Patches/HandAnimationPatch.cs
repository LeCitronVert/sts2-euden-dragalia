using EudenThePrince.EudenThePrinceCode.Visuals;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>Plays the <see cref="HandAnimation"/> when the Prince plays rock, paper or scissors, and when he grabs his relic.</summary>
[HarmonyPatch(typeof(NHandImage), "SetTextureToFightMove")]
public static class HandAnimationPatch
{
    [HarmonyPrefix]
    public static void Prefix(TextureRect ____textureRect, out Texture2D? __state) => __state = ____textureRect.Texture;

    [HarmonyPostfix]
    public static void Postfix(NHandImage __instance, TextureRect ____textureRect, Texture2D? __state)
    {
        if (__instance.Player.Character is Character.EudenThePrince) HandAnimation.Play(____textureRect, __state);
    }
}
