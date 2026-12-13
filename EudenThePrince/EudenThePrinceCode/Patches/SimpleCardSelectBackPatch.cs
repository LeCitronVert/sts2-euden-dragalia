using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>
/// The game's simplest card selection screen ignores <see cref="CardSelectorPrefs.Cancelable"/>, unlike the others. With it, this
/// one gets their back button too, which chooses nothing (<see cref="Dragons.ShapeshiftAction"/>).
/// </summary>
[HarmonyPatch(typeof(NSimpleCardSelectScreen), nameof(NSimpleCardSelectScreen._Ready))]
public static class SimpleCardSelectBackPatch
{
    private const string BackButtonScene = "res://scenes/ui/back_button.tscn";

    private static readonly AccessTools.FieldRef<NSimpleCardSelectScreen, CardSelectorPrefs> PrefsRef =
        AccessTools.FieldRefAccess<NSimpleCardSelectScreen, CardSelectorPrefs>("_prefs");
    private static readonly AccessTools.FieldRef<NSimpleCardSelectScreen, HashSet<CardModel>> SelectedRef =
        AccessTools.FieldRefAccess<NSimpleCardSelectScreen, HashSet<CardModel>>("_selectedCards");
    private static readonly Action<NSimpleCardSelectScreen> CompleteSelection =
        AccessTools.MethodDelegate<Action<NSimpleCardSelectScreen>>(AccessTools.Method(typeof(NSimpleCardSelectScreen), "CompleteSelection"));

    [HarmonyPostfix]
    public static void Postfix(NSimpleCardSelectScreen __instance)
    {
        if (!PrefsRef(__instance).Cancelable) return;

        var back = GD.Load<PackedScene>(BackButtonScene).Instantiate<NBackButton>();
        __instance.AddChild(back);
        back.Connect(NClickableControl.SignalName.Released, Callable.From((NButton _) =>
        {
            // Only once: the screen is about to close
            back.Disable();
            SelectedRef(__instance).Clear();
            CompleteSelection(__instance);
        }));
        back.Enable();
        // Hidden with the cards while looking at the fight
        __instance.GetNode<NPeekButton>("%PeekButton").AddTargets(back);
    }
}
