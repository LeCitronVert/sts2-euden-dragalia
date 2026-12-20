using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Wyrmprints;
using EudenThePrince.EudenThePrinceCode.Powers;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Runs;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// The local player's Dragon Gauge, after Dragalia Lost's: the Dragon's portrait, grey until it can be clicked to
/// shapeshift, with a bar of segments of 50% on its left: two, unless a Shareshift, a Father's Love or a Broken Identity is equipped. The bar shows the Dragon
/// Energy, then the Shapeshift Gauge (gold) while Shapeshifted, with what the enemies' intended attacks and Poison are about to take in red. Under the relics, in
/// combat only. While shapeshifting is locked, the portrait is black with a red stripe across it. On its right, what the Pacts
/// do (<see cref="PactColumn"/>). With <see cref="NewFormPower"/>, it can't be clicked, and shows the Overdrive Gauge (blue) during
/// Overdrive. With a <see cref="RenegadeQueen"/>, it's the same, but a click starts the Overdrive (<see cref="OverdriveToggle"/>). The other players see a <see cref="MiniDragonGauge"/>.
/// </summary>
public sealed class DragonGauge
{
    internal static readonly Color Frame = new("0a1c3c");
    private static readonly Color Border = new("dfe6f2");
    private static readonly Color ReadyBorder = new("ffd65a");
    private static readonly Color PortraitBack = new("14213a");
    internal static readonly Color Track = new("1b3a55");
    private static readonly Color FullSegment = new("bfe6ff");
    private static readonly Color PartialSegment = new("4a8ff0");
    private static readonly Color ShapeshiftSegment = new("ffc94a");
    private static readonly Color OverdriveSegment = new("2f6bff");
    private static readonly Color Forecast = new("ff2a2a");
    private static readonly Color HpLoss = new("ff6b6b");
    private static readonly Color LockStripe = new("d81e1e");

    private static readonly Vector2 Size = new(150f, 118f);
    private static readonly Rect2 Bar = new(0f, 0f, 26f, 118f);
    private static readonly Rect2 Portrait = new(30f, 0f, 120f, 118f);
    private const float BarInset = 5f;
    private const float SegmentGap = 6f;
    internal const int SegmentPercent = Shapeshifting.EnergyCost;
    private const float PortraitInset = 5f;
    private const float LockStripeWidth = 16f;
    private const float PactGap = 8f;
    /// <summary>Where the next gauge goes when the Pacts are shown.</summary>
    private const float PactColumnWidth = 78f;
    /// <summary>In milliseconds.</summary>
    private const ulong ForecastInterval = 100;
    /// <summary>The frame's cut corner, at the top right.</summary>
    private const float Cut = 28f;

    // Where it goes: under the relics, but never too far down (it then covers them instead)
    private const float LeftOffset = 12f;
    private const float VerticalGap = 8f;
    private const float RelicRowHeight = 68f;
    private const int MaxRowsAbove = 4;

    private const string GreyscaleShader = """
        shader_type canvas_item;
        uniform float grey : hint_range(0.0, 1.0) = 1.0;
        void fragment() {
            float light = dot(COLOR.rgb, vec3(0.299, 0.587, 0.114));
            COLOR.rgb = mix(COLOR.rgb, vec3(light), grey);
        }
        """;

    /// <summary>The middle of the gauge on screen: Dragons fly there.</summary>
    public static Vector2 ScreenCenter { get; private set; }

    /// <param name="Value">The bar, in %.</param>
    /// <param name="Capacity">The whole bar, in %.</param>
    /// <param name="Forecast">The part of it about to be lost, in %, and the HP lost after it.</param>
    /// <param name="Portrait">The path of the image. Null for none.</param>
    private readonly record struct State(decimal Value, int Capacity, ShapeshiftForecast Forecast, Mode Mode, bool IsReady, bool IsLocked, string? Portrait);

    internal enum Mode
    {
        DragonEnergy,
        Shapeshifted,
        /// <summary>Dragon Energy that will start an Overdrive.</summary>
        NewForm,
        Overdrive,
    }

    public Control Root { get; }

    private readonly NRelicInventory _relics;
    private readonly Polygon2D _portrait;
    private readonly ShaderMaterial _portraitMaterial;
    private readonly Label _label;
    /// <summary>The HP about to be lost once the Shapeshift Gauge is empty.</summary>
    private readonly Label _hpLossLabel;
    private readonly PactColumn _pacts = new();
    private State _state;
    private ShapeshiftForecast _forecast;
    private ulong _nextForecast;

    public DragonGauge(NRelicInventory relics)
    {
        _relics = relics;
        Root = new Control
        {
            Name = "EudenDragonGauge",
            Size = Size,
            Visible = false,
            // Placed by hand, even if the parent is a container
            TopLevel = true,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };

        _portraitMaterial = new ShaderMaterial { Shader = new Shader { Code = GreyscaleShader } };
        _portrait = new Polygon2D { Polygon = Octagon(Portrait, PortraitInset + 2f), Material = _portraitMaterial };
        Root.AddChild(_portrait);

        _label = CreateLabel(Size.Y - 34f);
        _hpLossLabel = CreateLabel(Size.Y - 60f);
        _hpLossLabel.AddThemeColorOverride("font_color", HpLoss);
        _pacts.Root.Position = new Vector2(Size.X + PactGap, 0f);
        Root.AddChild(_pacts.Root);

        Root.Draw += Draw;
        Root.GuiInput += OnGuiInput;
        Root.MouseEntered += ShowHoverTips;
        Root.MouseExited += () => NHoverTipSet.Remove(Root);
    }

    /// <summary>On the right of the portrait.</summary>
    private Label CreateLabel(float top)
    {
        var label = new Label
        {
            Position = new Vector2(Portrait.Position.X, top),
            Size = new Vector2(Portrait.Size.X - 10f, 26f),
            HorizontalAlignment = HorizontalAlignment.Right,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", 20);
        label.AddThemeColorOverride("font_outline_color", Frame);
        label.AddThemeConstantOverride("outline_size", 8);
        Root.AddChild(label);
        return label;
    }

    private static Player? LocalPlayer => LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState());

    // ── State ────────────────────────────────────────────────────────────────

    /// <summary>Every frame.</summary>
    public void Update()
    {
        if (!GodotObject.IsInstanceValid(Root) || !GodotObject.IsInstanceValid(_relics)) return;

        var player = CombatManager.Instance.IsInProgress ? LocalPlayer : null;
        var isVisible = player != null && IsUsedBy(player);
        if (Root.Visible != isVisible)
        {
            Root.Visible = isVisible;
            if (!isVisible)
            {
                NHoverTipSet.Remove(Root);
                _pacts.HideHoverTips();
            }
        }
        if (!isVisible) return;

        Root.GlobalPosition = TargetPosition();
        ScreenCenter = Root.GlobalPosition + Size / 2f;

        _pacts.Update(player!);
        var state = Read(player!);
        if (state != _state)
        {
            _state = state;
            Refresh();
        }
        // These pulse
        else if (state.IsReady || state.Forecast.Gauge > 0)
        {
            Root.QueueRedraw();
        }
    }

    /// <summary>The Prince, or anybody else who got a Dragon or some Dragon Energy.</summary>
    internal static bool IsUsedBy(Player player) =>
        player.Character is Character.EudenThePrince || Shapeshifting.Energy(player) > 0m
        || DragonPile.DragonsOf(player).Count > 0 || OverdriveToggle.IsUsedBy(player) || player.Creature.HasPower<ShapeshiftedPower>();

    /// <summary>Where another gauge can go: on the right of this one and its Pacts, or in its place when it's hidden.</summary>
    public Vector2 NextPosition() => TargetPosition() + new Vector2(Root.Visible ? Size.X + PactGap + PactColumnWidth : 0f, 0f);

    /// <summary>Not worked out again every frame: it asks everything in the fight.</summary>
    private ShapeshiftForecast Forecasted(Player player)
    {
        var now = Time.GetTicksMsec();
        if (now >= _nextForecast)
        {
            _nextForecast = now + ForecastInterval;
            _forecast = ShapeshiftForecast.Of(player);
        }
        return _forecast;
    }

    /// <summary>What a player's bar shows: its value and its size, in %.</summary>
    internal static (decimal Value, int Capacity, Mode Mode) ReadBar(Player player)
    {
        var capacity = Shapeshifting.Capacity(player);
        var creature = player.Creature;
        if (creature.HasPower<NewFormPower>() || OverdriveToggle.IsUsedBy(player))
        {
            return creature.GetPower<OverdrivePower>() is { } overdrive
                ? (overdrive.Amount * (decimal)capacity / overdrive.Max, capacity, Mode.Overdrive)
                : (Shapeshifting.Energy(player), capacity, Mode.NewForm);
        }
        return creature.GetPower<ShapeshiftedPower>() is { } power
            ? (power.Amount, Shapeshifting.GaugeCapacity(player), Mode.Shapeshifted)
            : (Shapeshifting.Energy(player), capacity, Mode.DragonEnergy);
    }

    /// <summary>The one the player became, which isn't in their Dragon Pile any more. Null while they aren't one.</summary>
    private static DragonCard? CurrentDragon(Player player) => player.Creature.GetPower<ShapeshiftedPower>()?.Dragon;

    private State Read(Player player)
    {
        var (value, capacity, mode) = ReadBar(player);
        var portrait = mode is Mode.NewForm or Mode.Overdrive
            ? Path.Join(MainFile.ResPath, "images", "gauge", player.Creature.HasPower<NewFormPower>() ? "new_form.png" : "renegade_queen.png")
            : (CurrentDragon(player) ?? DragonPile.DragonsOf(player).FirstOrDefault())?.GaugePortraitPath;
        var forecast = mode == Mode.Shapeshifted ? Forecasted(player) : default;
        var isEnergy = mode == Mode.DragonEnergy;
        return new State(value, capacity, forecast, mode, CanClick(player), isEnergy && Shapeshifting.IsLocked(player), portrait);
    }

    private static bool CanClick(Player player) =>
        (Shapeshifting.CanShapeshift(player) || OverdriveToggle.CanEnter(player))
        && !CombatManager.Instance.PlayerActionsDisabled
        && !CombatManager.Instance.IsPlayerReadyToEndTurn(player);

    private void Refresh()
    {
        _label.Text = $"{Math.Floor(_state.Value)}%";
        _hpLossLabel.Text = _state.Forecast.Hp > 0 ? $"-{_state.Forecast.Hp} HP" : "";
        Root.MouseDefaultCursorShape = _state.IsReady ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow;

        _portrait.Visible = _state.Portrait != null && !_state.IsLocked;
        if (_state.Portrait is { } portrait)
        {
            _portrait.Texture = GD.Load<Texture2D>(portrait);
            // The whole image over the frame's square
            var scale = _portrait.Texture.GetSize() / Portrait.Size;
            _portrait.UV = _portrait.Polygon.Select(point => (point - Portrait.Position) * scale).ToArray();
        }
        _portraitMaterial.SetShaderParameter("grey", _state.IsReady || _state.Mode is Mode.Shapeshifted or Mode.Overdrive ? 0f : 1f);
        Root.QueueRedraw();
    }

    private Vector2 TargetPosition()
    {
        var rect = _relics.GetGlobalRect();
        var maxBottom = rect.Position.Y + MaxRowsAbove * RelicRowHeight * _relics.GetGlobalTransform().Scale.Y;
        return new Vector2(rect.Position.X + LeftOffset, Math.Min(rect.End.Y, maxBottom) + VerticalGap);
    }

    // ── Mouse ────────────────────────────────────────────────────────────────

    private void OnGuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) return;
        Root.AcceptEvent();
        if (LocalPlayer is not { } player || !CanClick(player)) return;
        NHoverTipSet.Remove(Root);
        RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
            OverdriveToggle.IsUsedBy(player) ? new OverdriveAction(player) : new ShapeshiftAction(player));
    }

    private void ShowHoverTips()
    {
        if (LocalPlayer is not { } player) return;
        var key = _state.Mode switch
        {
            Mode.Shapeshifted => "EUDENTHEPRINCE-SHAPESHIFT_GAUGE",
            Mode.NewForm or Mode.Overdrive => OverdriveToggle.IsUsedBy(player)
                ? "EUDENTHEPRINCE-OVERDRIVE_GAUGE_TOGGLE" : "EUDENTHEPRINCE-OVERDRIVE_GAUGE",
            _ => "EUDENTHEPRINCE-DRAGON_GAUGE",
        };
        var description = new LocString("static_hover_tips", $"{key}.description");
        description.Add("Cost", Shapeshifting.EnergyCost);
        List<IHoverTip> tips = [new HoverTip(new LocString("static_hover_tips", $"{key}.title"), description)];
        if (_state.Mode is Mode.DragonEnergy or Mode.Shapeshifted)
            tips.AddRange(DragonPile.DragonsOf(player).Select(dragon => HoverTipFactory.FromCard(dragon)));
        tips.AddRange(WyrmprintPile.WyrmprintsOf(player).Select(card => HoverTipFactory.FromCard(card)));
        // Without an alignment, the game puts the text and the cards in the same place
#if STS2_BETA
        // The cards go under the text, or next to it when there's no room
        NHoverTipSet.CreateAndShow(Root, tips)?.SetAlignmentBelow(Root.GlobalPosition + new Vector2(0f, Size.Y + 8f));
#else
        // On the gauge's right: the cards, then the text (the game moves the cards there, having no room on the left)
        NHoverTipSet.CreateAndShow(Root, tips, HoverTipAlignment.Right);
#endif
    }

    // ── Drawing ──────────────────────────────────────────────────────────────

    private static float Pulse => 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() / 1000f * 5f);

    private static Vector2[] Octagon(Rect2 rect, float inset)
    {
        var (left, top) = rect.Position + new Vector2(inset, inset);
        var (right, bottom) = rect.End - new Vector2(inset, inset);
        // Keeps the cut's edge parallel and at the same distance
        var cut = Cut - inset * 0.6f;
        return [new(left, top), new(right - cut, top), new(right, top + cut), new(right, bottom), new(left, bottom)];
    }

    /// <summary>From the top left corner to the bottom right one, and past them.</summary>
    private static Vector2[] DiagonalStripe(Rect2 rect, float width)
    {
        var direction = rect.Size.Normalized();
        var side = direction.Orthogonal() * width / 2f;
        var start = rect.Position - direction * width;
        var end = rect.End + direction * width;
        return [start + side, end + side, end - side, start - side];
    }

    private void Draw()
    {
        Root.DrawColoredPolygon(Octagon(Portrait, 0f), Frame);
        Root.DrawColoredPolygon(Octagon(Portrait, PortraitInset),
            _state.IsReady ? Border.Lerp(ReadyBorder, 0.4f + 0.6f * Pulse) : Border);
        var inside = Octagon(Portrait, PortraitInset + 2f);
        Root.DrawColoredPolygon(inside, _state.IsLocked ? Colors.Black : PortraitBack);
        if (_state.IsLocked)
        {
            foreach (var part in Geometry2D.IntersectPolygons(inside, DiagonalStripe(Portrait, LockStripeWidth)))
                Root.DrawColoredPolygon(part, LockStripe);
        }

        Root.DrawRect(Bar, Frame);
        // From the bottom up
        var segments = SegmentCount(_state.Capacity);
        for (var i = 0; i < segments; i++) DrawSegment(i, segments);
    }

    /// <summary>The last one may be shorter.</summary>
    internal static int SegmentCount(int capacity) => Math.Max((capacity + SegmentPercent - 1) / SegmentPercent, 1);

    /// <summary>A whole segment's size, in the length all of them share.</summary>
    internal static float SegmentSize(float length, int capacity) => length * SegmentPercent / Math.Max(capacity, 1);

    /// <summary>The part of a segment that exists: 1, but for a shorter last one.</summary>
    internal static float SegmentPart(int index, int capacity) =>
        Math.Clamp((capacity - index * SegmentPercent) / (float)SegmentPercent, 0f, 1f);

    /// <param name="filled">The part of the segment that is, from 0 to 1.</param>
    internal static Color SegmentColor(Mode mode, float filled) => mode switch
    {
        Mode.Shapeshifted => ShapeshiftSegment,
        Mode.Overdrive => OverdriveSegment,
        _ => filled >= 1f ? FullSegment : PartialSegment,
    };

    private void DrawSegment(int index, int count)
    {
        // Thinner when there are many
        var gap = Math.Min(SegmentGap, 2f * SegmentGap / count);
        var height = SegmentSize(Bar.Size.Y - 2f * BarInset - (count - 1) * gap, _state.Capacity);
        var bottom = Bar.End.Y - BarInset - index * (height + gap);
        var left = Bar.Position.X + BarInset;
        var width = Bar.Size.X - 2f * BarInset;

        // Part of the segment below a value of the whole bar
        float Filled(float value) => Math.Clamp((value - index * SegmentPercent) / SegmentPercent, 0f, 1f);
        void Fill(float from, float to, Color color)
        {
            if (to > from) Root.DrawRect(new Rect2(left, bottom - height * to, width, height * (to - from)), color);
        }

        var value = (float)_state.Value;
        var filled = Filled(value);
        var kept = Filled(value - _state.Forecast.Gauge);
        Fill(0f, SegmentPart(index, _state.Capacity), Track);
        Fill(0f, filled, SegmentColor(_state.Mode, filled));
        Fill(kept, filled, Forecast.Lerp(ShapeshiftSegment, 0.5f * Pulse));
    }
}
