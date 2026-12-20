using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace EudenThePrince.EudenThePrinceCode.Audio;

/// <summary>
/// Character select: Euden's theme plays while his button is hovered or selected, with the menu music muted meanwhile.
/// </summary>
[HarmonyPatch]
public static class CharacterSelectMusic
{
    private static bool _hovered;
    private static bool _selected;
    private static bool _muted;

    private static bool IsEuden(NCharacterSelectButton button) =>
        !button.IsLocked && button.Character is Character.EudenThePrince;

    /// <summary>Deferred, so that other mods with a select theme are done stopping theirs (which brings the menu music back).</summary>
    private static void Refresh() => Callable.From(() =>
    {
        if (_hovered || _selected)
        {
            if (!ModMusic.Play(ModMusic.CharacterSelect)) return;
            NAudioManager.Instance?.SetBgmVol(0f);
            _muted = true;
        }
        else
        {
            Stop();
        }
    }).CallDeferred();

    private static void Stop()
    {
        if (ModMusic.IsPlaying(ModMusic.CharacterSelect)) ModMusic.Stop(fade: false);
        if (!_muted) return;
        _muted = false;
        NAudioManager.Instance?.SetBgmVol(SaveManager.Instance.SettingsSave.VolumeBgm);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NCharacterSelectButton), "OnFocus")]
    public static void Hover(NCharacterSelectButton __instance)
    {
        if (!IsEuden(__instance)) return;
        _hovered = true;
        Refresh();
    }

    /// <summary>Any button: another character's theme may have replaced Euden's while it was hovered.</summary>
    [HarmonyPostfix, HarmonyPatch(typeof(NCharacterSelectButton), "OnUnfocus")]
    public static void Unhover(NCharacterSelectButton __instance)
    {
        if (IsEuden(__instance)) _hovered = false;
        if (_muted || _selected) Refresh();
    }

    /// <summary>In case a screen went away without saying so.</summary>
    [HarmonyPrefix, HarmonyPatch(typeof(RunManager), nameof(RunManager.Launch))]
    public static void Leave()
    {
        _hovered = _selected = false;
        Stop();
    }

    /// <summary>Every mode has its own character select screen, with the same buttons. The live branch doesn't have all of them.</summary>
    private static IEnumerable<MethodBase> OfScreens(params string[] methods) =>
        AccessTools.GetTypesFromAssembly(typeof(ICharacterSelectButtonDelegate).Assembly)
            .Where(type => type.IsClass && typeof(ICharacterSelectButtonDelegate).IsAssignableFrom(type))
            .SelectMany(screen => methods.Select(method => AccessTools.DeclaredMethod(screen, method)))
            .Where(method => method != null);

    [HarmonyPatch]
    public static class SelectPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => OfScreens(nameof(NCharacterSelectScreen.SelectCharacter));

        [HarmonyPostfix]
        public static void Select(NCharacterSelectButton charSelectButton)
        {
            _selected = IsEuden(charSelectButton);
            if (!_selected) _hovered = false;
            if (_muted || _selected) Refresh();
        }
    }

    /// <summary>Right away when leaving: the run's music is about to start.</summary>
    [HarmonyPatch]
    public static class LeavePatch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
            OfScreens(nameof(NCharacterSelectScreen.OnSubmenuClosed), nameof(NCharacterSelectScreen.BeginRun));

        [HarmonyPrefix]
        public static void Prefix() => Leave();
    }
}
