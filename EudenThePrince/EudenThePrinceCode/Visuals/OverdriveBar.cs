using EudenThePrince.EudenThePrinceCode.Overdrive;
using EudenThePrince.EudenThePrinceCode.Powers;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// An enemy's revealed Overdrive Gauge, after Dragalia Lost's: a thinner bar under the right part of its health bar, with
/// "OVERDRIVE!" over its bottom edge ("OD!" on small enemies). During a Break, it's full and blue, and says "BREAK!" (tools/build_gauge_words.py).
/// The powers and the name move down to make room for it. While an Attack is held over the enemy, the part it would take
/// pulses in red, and a faded "BREAK!" takes the word's place if nothing would be left (<see cref="OverdriveForecast"/>).
/// A player's (<see cref="OverdrivePower"/>) looks the same, but it's blue, with "OD!", and red during their Break
/// (<see cref="PlayerBreakPower"/>). It goes away when neither is there any more.
/// </summary>
public static class OverdriveBar
{
    private const string NodeName = "EudenOverdriveBar";
    private const string FillName = "Fill";
    private const string WordName = "Word";
    private const string ForecastName = "Forecast";

    internal static readonly Color Frame = new("0a1a2e");
    internal static readonly Color Track = new("465058");
    // From left to right
    private static readonly Color[] OrangeColors = [new("f6d766"), new("ee9c48"), new("f8cf6a")];
    internal static readonly Color[] BlueColors = [new("8fdcff"), new("3c8cf0"), new("7fd0ff")];
    internal static readonly Color[] RedColors = [new("ff9a8a"), new("d8262c"), new("ff7f70")];
    private static readonly Color Forecast = new("a81616");
    /// <summary>Its opacity goes back and forth between 1 and this.</summary>
    private const float ForecastFade = 0.45f;
    private const float ForecastPulse = 0.45f;
    private const float ForecastWordOpacity = 0.5f;

    // Under the 16 px high health bar
    private const float Top = 16f;
    private const float Height = 12f;
    private const float Border = 2f;
    /// <summary>Where the gauge starts, as a part of the health bar's width.</summary>
    private const float Start = 0.17f;
    private const float RightInset = 3f;

    private const float WordTop = 5f;
    private const float WordHeight = 27f;
    /// <summary>Space right of the word, as a part of the gauge's width.</summary>
    private const float WordRightGap = 0.13f;
    /// <summary>On small enemies, the word shrinks to this part of the gauge's width.</summary>
    private const float MaxWordWidth = 0.8f;

    /// <summary>When "OVERDRIVE!" would shrink below this height, it's "OD!" instead.</summary>
    private const float MinOverdriveHeight = 20f;

    /// <summary>How far the powers and the name move down.</summary>
    private const float Room = 30f;

    private const float TweenSeconds = 0.25f;

    private static readonly AccessTools.FieldRef<NPowerContainer, Vector2?> PowersPositionRef =
        AccessTools.FieldRefAccess<NPowerContainer, Vector2?>("_originalPosition");

    /// <summary>What a bar shows.</summary>
    /// <param name="Ratio">The part of it that's filled, from 0 to 1.</param>
    private readonly record struct Look(float Ratio, Texture2D Fill, string Word);

    private static readonly Lazy<Texture2D> OrangeFill = new(() => Gradient(OrangeColors));
    private static readonly Lazy<Texture2D> BlueFill = new(() => Gradient(BlueColors));
    private static readonly Lazy<Texture2D> RedFill = new(() => Gradient(RedColors));

    /// <summary>Null when the creature has no bar.</summary>
    private static Look? LookOf(Creature creature)
    {
        if (creature.IsPlayer)
        {
            if (creature.HasPower<PlayerBreakPower>()) return new Look(1f, RedFill.Value, "break_player");
            return creature.GetPower<OverdrivePower>() is { } overdrive
                ? new Look(Math.Clamp(overdrive.Amount / (float)overdrive.Max, 0f, 1f), BlueFill.Value, "overdrive_player")
                : null;
        }
        if (OverdriveGauges.Of(creature) is not { } gauge) return null;
        return creature.HasPower<BreakPower>()
            ? new Look(1f, BlueFill.Value, "break")
            : new Look((float)(gauge.Value / gauge.Max), OrangeFill.Value, "overdrive");
    }

    public static void Refresh(Creature creature)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(creature) is not { } node) return;
        if (Find<NHealthBar>(node)?.HpBarContainer is not { } container) return;

        var bar = container.GetNodeOrNull<Control>(NodeName);
        if (LookOf(creature) is not { } look)
        {
            // A player's only: the enemies keep theirs
            if (bar == null || !creature.IsPlayer) return;
            container.RemoveChild(bar);
            bar.QueueFree();
            MakeRoom(node, -Room);
            return;
        }
        if (bar == null)
        {
            bar = Create(container);
            MakeRoom(node, Room);
        }

        var fill = bar.GetNode<TextureRect>($"Track/{FillName}");
        fill.Texture = look.Fill;
        fill.CreateTween().TweenProperty(fill, "anchor_right", look.Ratio, TweenSeconds);
        SetWord(container, bar, look.Word);
    }

    /// <summary>What the card would do to this enemy's gauge, until <see cref="HideForecasts"/>.</summary>
    public static void ShowForecast(CardModel card, Creature enemy)
    {
        if (OverdriveGauges.Of(enemy) is not { } gauge || OverdriveForecast.Of(card, enemy) is not { } forecast) return;
        if (NCombatRoom.Instance?.GetCreatureNode(enemy) is not { } node) return;
        if (Find<NHealthBar>(node)?.HpBarContainer is not { } container) return;
        if (container.GetNodeOrNull<Control>(NodeName) is not { } bar) return;

        var lost = new ColorRect
        {
            Name = ForecastName,
            Color = Forecast,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorLeft = (float)(forecast.Left / gauge.Max),
            AnchorRight = (float)(gauge.Value / gauge.Max),
            AnchorBottom = 1f,
        };
        bar.GetNode("Track").AddChild(lost);
        var pulse = lost.CreateTween().SetLoops();
        pulse.TweenProperty(lost, "modulate:a", ForecastFade, ForecastPulse).SetTrans(Tween.TransitionType.Sine);
        pulse.TweenProperty(lost, "modulate:a", 1f, ForecastPulse).SetTrans(Tween.TransitionType.Sine);

        if (forecast.Breaks) SetWord(container, bar, "break", ForecastWordOpacity);
    }

    public static void HideForecasts()
    {
        if (NCombatRoom.Instance is not { } room) return;
        foreach (var node in room.CreatureNodes)
        {
            if (OverdriveGauges.Of(node.Entity) == null) continue;
            if (Find<NHealthBar>(node)?.HpBarContainer is not { } container) continue;
            if (container.GetNodeOrNull<Control>(NodeName) is not { } bar) continue;
            if (bar.GetNodeOrNull($"Track/{ForecastName}") is not { } lost) continue;
            // Right away: another one may take its name
            lost.GetParent().RemoveChild(lost);
            lost.QueueFree();
            SetWord(container, bar, node.Entity.HasPower<BreakPower>() ? "break" : "overdrive");
        }
    }

    private static Control Create(Control container)
    {
        var bar = new ColorRect
        {
            Name = NodeName,
            Color = Frame,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorLeft = Start,
            AnchorRight = 1f,
            OffsetTop = Top,
            OffsetRight = -RightInset,
            OffsetBottom = Top + Height,
        };
        var track = new ColorRect
        {
            Name = "Track",
            Color = Track,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            OffsetLeft = Border,
            OffsetTop = Border,
            OffsetRight = -Border,
            OffsetBottom = -Border,
        };
        track.AddChild(new TextureRect
        {
            Name = FillName,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorRight = 1f,
            AnchorBottom = 1f,
        });
        bar.AddChild(track);
        bar.AddChild(new TextureRect
        {
            Name = WordName,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorLeft = 1f,
            AnchorRight = 1f,
        });
        container.AddChild(bar);
        // Behind the HP number, which is taller than the health bar
        container.MoveChild(bar, 0);
        return bar;
    }

    private static void SetWord(Control container, Control bar, string name, float opacity = 1f)
    {
        var word = bar.GetNode<TextureRect>(WordName);
        var gaugeWidth = container.Size.X * (1f - Start) - RightInset;
        word.Modulate = Colors.White with { A = opacity };
        word.Texture = WordTexture(name);
        if (name == "overdrive" && WordWidth(word.Texture, gaugeWidth) / Aspect(word.Texture) < MinOverdriveHeight)
            word.Texture = WordTexture("overdrive_short");
        var width = WordWidth(word.Texture, gaugeWidth);
        word.OffsetRight = -gaugeWidth * WordRightGap;
        word.OffsetLeft = word.OffsetRight - width;
        word.OffsetTop = WordTop;
        word.OffsetBottom = WordTop + width / Aspect(word.Texture);
    }

    private static float WordWidth(Texture2D word, float gaugeWidth) => Math.Min(WordHeight * Aspect(word), gaugeWidth * MaxWordWidth);

    private static float Aspect(Texture2D word) => word.GetSize().Aspect();

    private static void MakeRoom(Node creatureNode, float room)
    {
        var down = new Vector2(0f, room);
        if (Find<NPowerContainer>(creatureNode) is { } powers)
        {
            // It goes back to this one whenever its powers change
            if (PowersPositionRef(powers) is { } position) PowersPositionRef(powers) = position + down;
            powers.Position += down;
        }
        if (Find<NCreatureStateDisplay>(creatureNode)?.GetNodeOrNull<Control>("%NameplateContainer") is { } name)
            name.Position += down;
    }

    /// <param name="name">"overdrive", "overdrive_short", "break", "overdrive_player" or "break_player".</param>
    internal static Texture2D WordTexture(string name) =>
        GD.Load<Texture2D>(Path.Join(MainFile.ResPath, "images", "gauge", $"{name}.png"));

    private static GradientTexture2D Gradient(Color[] colors) => new()
    {
        Gradient = new Gradient { Offsets = [0f, 0.5f, 1f], Colors = colors },
        Width = 128,
        Height = 1,
    };

    private static T? Find<T>(Node node) where T : Node =>
        node as T ?? node.GetChildren().Select(Find<T>).FirstOrDefault(found => found != null);
}
