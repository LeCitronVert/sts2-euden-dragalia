using EudenThePrince.EudenThePrinceCode.Powers;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>
/// While Shapeshifted, the HP go through the colours of the rainbow. Poison takes the Shapeshift Gauge first: its
/// forecast is shown there instead, with the HP that what's left of it would take (<see cref="Visuals.DragonGauge"/>). Doom's stays: it still kills.
/// </summary>
[HarmonyPatch(typeof(NHealthBar), nameof(NHealthBar.RefreshValues))]
public static class ShapeshiftHealthBarPatch
{
    private const string RainbowShader = """
        shader_type canvas_item;
        void fragment() {
            float hue = fract(TIME * 0.25 - SCREEN_UV.x * 3.0);
            vec3 rainbow = clamp(abs(mod(hue * 6.0 + vec3(0.0, 4.0, 2.0), 6.0) - 3.0) - 1.0, 0.0, 1.0);
            COLOR = vec4(texture(TEXTURE, UV).rgb * mix(rainbow, vec3(1.0), 0.15), COLOR.a);
        }
        """;

    /// <summary>The game's own, when nothing is about to kill.</summary>
    private static readonly Color LabelOutline = new("900000");

    private static readonly AccessTools.FieldRef<NHealthBar, Creature> CreatureRef =
        AccessTools.FieldRefAccess<NHealthBar, Creature>("_creature");
    private static readonly AccessTools.FieldRef<NHealthBar, Control> HpRef =
        AccessTools.FieldRefAccess<NHealthBar, Control>("_hpForeground");
    private static readonly AccessTools.FieldRef<NHealthBar, Control> PoisonRef =
        AccessTools.FieldRefAccess<NHealthBar, Control>("_poisonForeground");
    private static readonly AccessTools.FieldRef<NHealthBar, MegaLabel> LabelRef =
        AccessTools.FieldRefAccess<NHealthBar, MegaLabel>("_hpLabel");

    private static ShaderMaterial? _rainbow;

    [HarmonyPostfix]
    public static void Postfix(NHealthBar __instance)
    {
        var creature = CreatureRef(__instance);
        var hp = HpRef(__instance);
        if (creature == null || hp == null) return;

        if (creature.CurrentHp <= 0 || !creature.HasPower<ShapeshiftedPower>())
        {
            if (_rainbow != null && hp.Material == _rainbow) hp.Material = null;
            return;
        }

        _rainbow ??= new ShaderMaterial { Shader = new Shader { Code = RainbowShader } };
        hp.Material = _rainbow;

        var poison = PoisonRef(__instance);
        if (!poison.Visible) return;
        // Poison's part goes back to the HP
        poison.Visible = false;
        hp.Visible = true;
        hp.OffsetRight = poison.OffsetRight;
        var label = LabelRef(__instance);
        label.AddThemeColorOverride("font_color", StsColors.cream);
        label.AddThemeColorOverride("font_outline_color", LabelOutline);
    }
}
