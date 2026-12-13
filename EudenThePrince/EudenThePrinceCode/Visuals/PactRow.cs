using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Runs;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>An effect in the <see cref="PactColumn"/>: its icon, its amount, and what it does when hovered. A click shows the player's Dragons.</summary>
public sealed class PactRow
{
    private const float IconSize = 30f;
    private const float Width = 70f;
    private const float LabelGap = 6f;

    private static readonly Color Outline = new("0a1c3c");

    public Control Root { get; }

    private readonly string _key;
    private readonly Texture2D _icon;
    private readonly Func<DragonCard, decimal> _pact;
    private readonly Func<IHoverTip>? _extraTip;
    private readonly Label _label;
    private decimal _amount;

    /// <param name="key">The end of its localization key.</param>
    /// <param name="pact">What one Dragon adds to it.</param>
    /// <param name="extraTip">Explains the word it's about.</param>
    public PactRow(string key, Texture2D icon, Func<DragonCard, decimal> pact, Func<IHoverTip>? extraTip = null)
    {
        _key = $"EUDENTHEPRINCE-PACT_{key}";
        _icon = icon;
        _pact = pact;
        _extraTip = extraTip;

        Root = new Control
        {
            Name = key,
            CustomMinimumSize = new Vector2(Width, IconSize),
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            Visible = false,
        };
        Root.AddChild(new TextureRect
        {
            Texture = icon,
            // Before the size, which can't be smaller than the texture without it
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = new Vector2(IconSize, IconSize),
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        _label = new Label
        {
            Position = new Vector2(IconSize + LabelGap, 0f),
            Size = new Vector2(Width - IconSize - LabelGap, IconSize),
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _label.AddThemeFontSizeOverride("font_size", 22);
        _label.AddThemeColorOverride("font_outline_color", Outline);
        _label.AddThemeConstantOverride("outline_size", 8);
        Root.AddChild(_label);

        Root.GuiInput += OnGuiInput;
        Root.MouseEntered += ShowHoverTips;
        Root.MouseExited += HideHoverTips;
    }

    private static Player? LocalPlayer => LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState());

    public void Update(Player player)
    {
        var amount = Shapeshifting.SumPacts(player, _pact);
        if (amount == _amount) return;
        _amount = amount;
        _label.Text = $"{amount:0.##}";
        Root.Visible = amount > 0m;
        // Its text may be out of date
        HideHoverTips();
    }

    public void HideHoverTips() => NHoverTipSet.Remove(Root);

    private void OnGuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) return;
        Root.AcceptEvent();
        if (LocalPlayer is not { } player) return;
        HideHoverTips();
        DragonPile.ToggleScreen(player);
    }

    private void ShowHoverTips()
    {
        HideHoverTips();
        if (LocalPlayer is not { } player) return;

        var description = new LocString("static_hover_tips", $"{_key}.description");
        description.Add("Amount", _amount);
        description.Add("Dragons", string.Join(", ", Shapeshifting.ActivePacts(player).Where(dragon => _pact(dragon) > 0m)
            .Select(dragon => dragon.Title).Distinct()));
        List<IHoverTip> tips =
        [
            new HoverTip(new LocString("static_hover_tips", $"{_key}.title"), description, _icon),
            HoverTipFactory.FromKeyword(DragonKeywords.Pact),
        ];
        if (_extraTip != null) tips.Add(_extraTip());
        NHoverTipSet.CreateAndShow(Root, tips, HoverTipAlignment.Right);
    }
}
