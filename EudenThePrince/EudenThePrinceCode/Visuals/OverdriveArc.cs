using EudenThePrince.EudenThePrinceCode.Powers;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// A player's Overdrive Gauge (<see cref="OverdrivePower"/>): an arc under their feet, that looks like the enemies'
/// <see cref="OverdriveBar"/>. It drains from its right end. During their Break (<see cref="PlayerBreakPower"/>), it's full and
/// blue. Every player sees it.
/// </summary>
public sealed class OverdriveArc
{
    private const string NodeName = "EudenOverdriveArc";

    // From the left end, down under the feet, to the right end (y points down: 90 degrees is the bottom)
    private const float StartDegrees = 160f;
    private const float EndDegrees = 20f;
    private const float Thickness = 10f;
    private const float Border = 2f;
    private const int Steps = 48;

    // The ellipse it's a part of
    private const float MinRadius = 90f;
    private const float Flatness = 0.38f;
    /// <summary>Between its lowest point and the character's.</summary>
    private const float BottomGap = 4f;

    private const float WordHeight = 24f;
    /// <summary>Where the word's middle is, as a part of the horizontal radius: over the arc's lower edge, on the right.</summary>
    private const float WordCenter = 0.78f;
    private const float WordBottom = 3f;

    private const float FadeSeconds = 0.2f;
    /// <summary>How fast the fill follows the gauge.</summary>
    private const float FillSpeed = 12f;

    private readonly Creature _creature;
    private readonly Node2D _root;
    private readonly Sprite2D _word;
    private readonly Vector2 _radii;
    private float _ratio = 1f;
    private bool _isBroken;

    /// <summary>Until their Overdrive and its Break are over.</summary>
    public static void Show(Creature creature)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(creature) is not { Visuals: { } visuals }) return;
        if (visuals.GetNodeOrNull(NodeName) != null) return;
        _ = new OverdriveArc(creature, visuals);
    }

    private OverdriveArc(Creature creature, NCreatureVisuals visuals)
    {
        _creature = creature;
        var bounds = visuals.Bounds.GetRect();
        var radius = Math.Max(MinRadius, bounds.Size.X * 0.55f + 20f);
        _radii = new Vector2(radius, radius * Flatness);
        _root = new Node2D
        {
            Name = NodeName,
            Position = new Vector2(bounds.GetCenter().X, bounds.End.Y - _radii.Y - BottomGap),
            Modulate = Colors.White with { A = 0f },
        };
        _root.Draw += Draw;
        _word = new Sprite2D();
        _root.AddChild(_word);
        SetWord();
        visuals.AddChild(_root);

        var tree = _root.GetTree();
        tree.ProcessFrame += Update;
        _root.TreeExiting += () => tree.ProcessFrame -= Update;
    }

    private void Update()
    {
        var overdrive = _creature.GetPower<OverdrivePower>();
        var isBroken = overdrive == null && _creature.HasPower<PlayerBreakPower>();
        var delta = (float)_root.GetProcessDeltaTime();

        // Between the two, neither is there for a moment: the fade hides it
        var isOn = overdrive != null || isBroken;
        var alpha = Mathf.MoveToward(_root.Modulate.A, isOn ? 1f : 0f, delta / FadeSeconds);
        _root.Modulate = Colors.White with { A = alpha };
        if (!isOn)
        {
            if (alpha <= 0f) _root.QueueFree();
            return;
        }

        if (isBroken != _isBroken)
        {
            _isBroken = isBroken;
            SetWord();
            _root.QueueRedraw();
        }
        var target = overdrive == null ? 1f : Math.Clamp(overdrive.Amount / (float)overdrive.Max, 0f, 1f);
        if (Mathf.IsEqualApprox(_ratio, target)) return;
        _ratio = Mathf.Abs(target - _ratio) < 0.002f ? target : Mathf.Lerp(_ratio, target, 1f - Mathf.Exp(-FillSpeed * delta));
        _root.QueueRedraw();
    }

    private void SetWord()
    {
        _word.Texture = OverdriveBar.WordTexture(_isBroken ? "break" : "overdrive");
        _word.Scale = Vector2.One * WordHeight / _word.Texture.GetHeight();
        _word.Position = new Vector2(_radii.X * WordCenter, _radii.Y + BottomGap + WordBottom - WordHeight / 2f);
    }

    // ── Drawing ──────────────────────────────────────────────────────────────

    private Vector2 Point(float ratio, float offset)
    {
        var angle = Mathf.DegToRad(Mathf.Lerp(StartDegrees, EndDegrees, ratio));
        return (_radii + new Vector2(offset, offset)) * Vector2.FromAngle(angle);
    }

    private void Draw()
    {
        // A little past each end
        var past = Border / (_radii.X * Mathf.DegToRad(StartDegrees - EndDegrees));
        DrawBand(-past, 1f + past, Thickness + 2f * Border, [OverdriveBar.Frame]);
        DrawBand(0f, 1f, Thickness, [OverdriveBar.Track]);
        DrawBand(0f, _ratio, Thickness, _isBroken ? OverdriveBar.BreakColors : OverdriveBar.OverdriveColors);
    }

    /// <param name="colors">At the same distance from each other, from left to right.</param>
    private void DrawBand(float from, float to, float thickness, Color[] colors)
    {
        if (to <= from) return;
        var half = thickness / 2f;
        for (var i = 0; i < Steps; i++)
        {
            float start = i / (float)Steps, end = (i + 1) / (float)Steps;
            var (left, right) = (Mathf.Lerp(from, to, start), Mathf.Lerp(from, to, end));
            var (leftColor, rightColor) = (ColorAt(colors, start), ColorAt(colors, end));
            _root.DrawPrimitive([Point(left, half), Point(right, half), Point(right, -half), Point(left, -half)],
                [leftColor, rightColor, rightColor, leftColor], []);
        }
    }

    private static Color ColorAt(Color[] colors, float position)
    {
        var place = position * (colors.Length - 1);
        var index = Math.Min((int)place, Math.Max(colors.Length - 2, 0));
        return colors[index].Lerp(colors[Math.Min(index + 1, colors.Length - 1)], place - index);
    }
}
