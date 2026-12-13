using EudenThePrince.EudenThePrinceCode.ExaltedGlories;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Runs;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// The team's Exalted Glory gauge (<see cref="ExaltedGloryCharge"/>), on the right of the <see cref="DragonGauge"/> and its Pacts: a
/// bar, and an icon that whoever readied it can click once it's full. Every player sees it, with the cards everybody sent there.
/// </summary>
public sealed class ExaltedGloryGauge
{
    private static readonly Color Frame = new("0a1c3c");
    private static readonly Color Border = new("dfe6f2");
    private static readonly Color ReadyBorder = new("ffd65a");
    private static readonly Color Track = new("1b3a55");
    private static readonly Color Fill = new("ffb52e");
    private static readonly Color FullFill = new("fff0a8");
    private static readonly Color Waiting = new(0.55f, 0.55f, 0.6f);

    private static readonly Vector2 Size = new(112f, 84f);
    private static readonly Rect2 Bar = new(0f, 0f, 22f, 84f);
    private static readonly Rect2 IconFrame = new(26f, 0f, 84f, 84f);
    private const float BarInset = 5f;
    private const float BorderInset = 4f;
    private const float IconInset = 7f;

    /// <summary>The middle of the gauge on screen: the chosen cards fly there.</summary>
    public static Vector2 ScreenCenter { get; private set; }

    private readonly record struct State(decimal Ratio, bool IsReady);

    public Control Root { get; }

    private readonly DragonGauge _dragonGauge;
    private readonly TextureRect _icon;
    private readonly Label _label;
    private State _state;

    public ExaltedGloryGauge(DragonGauge dragonGauge)
    {
        _dragonGauge = dragonGauge;
        Root = new Control
        {
            Name = "EudenExaltedGloryGauge",
            Size = Size,
            Visible = false,
            // Placed by hand, even if the parent is a container
            TopLevel = true,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        _icon = new TextureRect
        {
            Texture = GD.Load<Texture2D>(Path.Join(MainFile.ResPath, "images", "gauge", "exalted_glory.png")),
            Position = IconFrame.Position + new Vector2(IconInset, IconInset),
            Size = IconFrame.Size - 2f * new Vector2(IconInset, IconInset),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        Root.AddChild(_icon);
        _label = new Label
        {
            Position = new Vector2(IconFrame.Position.X, Size.Y - 32f),
            Size = new Vector2(IconFrame.Size.X - 9f, 26f),
            HorizontalAlignment = HorizontalAlignment.Right,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _label.AddThemeFontSizeOverride("font_size", 18);
        _label.AddThemeColorOverride("font_outline_color", Frame);
        _label.AddThemeConstantOverride("outline_size", 8);
        Root.AddChild(_label);
        Refresh();

        Root.Draw += Draw;
        Root.GuiInput += OnGuiInput;
        Root.MouseEntered += ShowHoverTips;
        Root.MouseExited += () => NHoverTipSet.Remove(Root);
    }

    private static Player? LocalPlayer => LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState());

    /// <summary>Every frame, after the <see cref="DragonGauge"/>.</summary>
    public void Update()
    {
        if (!GodotObject.IsInstanceValid(Root) || !GodotObject.IsInstanceValid(_dragonGauge.Root)) return;

        var player = CombatManager.Instance.IsInProgress ? LocalPlayer : null;
        var combat = player?.Creature.CombatState;
        var gauge = combat == null ? null : ExaltedGloryCharge.Of(combat);
        if (Root.Visible != (gauge != null))
        {
            Root.Visible = gauge != null;
            if (gauge == null) NHoverTipSet.Remove(Root);
        }
        if (gauge == null) return;

        Root.GlobalPosition = _dragonGauge.NextPosition();
        ScreenCenter = Root.GlobalPosition + Size / 2f;

        var state = new State(gauge.Charge / ExaltedGloryCharge.Max(combat!), CanClick(player!));
        if (state != _state)
        {
            _state = state;
            Refresh();
        }
        else if (state.IsReady)
        {
            // It pulses
            Root.QueueRedraw();
        }
    }

    private static bool CanClick(Player player) =>
        ExaltedGloryCharge.CanTrigger(player)
        && !CombatManager.Instance.PlayerActionsDisabled
        && !CombatManager.Instance.IsPlayerReadyToEndTurn(player);

    private void Refresh()
    {
        _label.Text = $"{Math.Floor(_state.Ratio * 100m)}%";
        _icon.Modulate = _state.Ratio >= 1m ? Colors.White : Waiting;
        Root.MouseDefaultCursorShape = _state.IsReady ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow;
        Root.QueueRedraw();
    }

    private void OnGuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) return;
        Root.AcceptEvent();
        if (LocalPlayer is not { } player || !CanClick(player)) return;
        NHoverTipSet.Remove(Root);
        RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new ExaltedGloryAction(player));
    }

    private void ShowHoverTips()
    {
        if (LocalPlayer?.Creature.CombatState is not { } combat) return;
        const string key = "EUDENTHEPRINCE-EXALTED_GLORY";
        List<IHoverTip> tips =
            [new HoverTip(new LocString("static_hover_tips", $"{key}.title"), new LocString("static_hover_tips", $"{key}.description"))];
        tips.AddRange(combat.Players.SelectMany(ExaltedGloryPile.CardsOf).Select(card => HoverTipFactory.FromCard(card)));
#if STS2_BETA
        NHoverTipSet.CreateAndShow(Root, tips)?.SetAlignmentBelow(Root.GlobalPosition + new Vector2(0f, Size.Y + 8f));
#else
        NHoverTipSet.CreateAndShow(Root, tips, HoverTipAlignment.Right);
#endif
    }

    private void Draw()
    {
        var pulse = 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() / 1000f * 5f);
        Root.DrawRect(IconFrame, Frame);
        Root.DrawRect(IconFrame.Grow(-BorderInset), _state.IsReady ? Border.Lerp(ReadyBorder, 0.4f + 0.6f * pulse) : Border);

        Root.DrawRect(Bar, Frame);
        var inside = Bar.Grow(-BarInset);
        Root.DrawRect(inside, Track);
        var height = inside.Size.Y * (float)Math.Clamp(_state.Ratio, 0m, 1m);
        if (height > 0f)
            Root.DrawRect(new Rect2(inside.Position.X, inside.End.Y - height, inside.Size.X, height), _state.Ratio >= 1m ? FullFill : Fill);
    }
}
