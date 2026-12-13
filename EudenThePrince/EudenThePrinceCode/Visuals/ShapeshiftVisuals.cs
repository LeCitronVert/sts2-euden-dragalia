using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// What shapeshifting looks like: an aura grows around the Prince, then a screen flash hides him turning into the dragon
/// (the swap itself is in scenes/prince_visuals.gd). Other characters have no aura, and a <see cref="DragonStandIn"/>.
/// </summary>
public static class ShapeshiftVisuals
{
    private const string AuraName = "ShapeshiftAura";

    private static readonly Color AuraColor = new("ffc21f");
    private static readonly Color FlashColor = new("fffbe6");

    private const float AuraGrowth = 0.6f;
    private const float FlashIn = 0.1f;
    private const float FlashHold = 0.08f;
    private const float FlashOut = 0.5f;
    /// <summary>Over all of the game's interface.</summary>
    private const int FlashLayer = 100;

    /// <summary>Starts the aura, which stays until the swap.</summary>
    public static void Charge(Creature creature)
    {
        if (FindModel(creature) is not Sprite2D model) return;
        RemoveAura(model);

        // Drawn from the model's own picture, so it follows every move
        var material = new ShaderMaterial
        {
            Shader = GD.Load<Shader>(Path.Join(MainFile.ResPath, "shaders", "shapeshift_aura.gdshader")),
        };
        material.SetShaderParameter("power", 0f);
        var aura = new Sprite2D
        {
            Name = AuraName,
            Texture = model.Texture,
            Material = material,
            ShowBehindParent = true,
        };
        aura.AddChild(Sparks(model));
        model.AddChild(aura);
        aura.CreateTween()
            .TweenMethod(Callable.From<float>(power => material.SetShaderParameter("power", power)), 0f, 1f, AuraGrowth)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    /// <summary>Shows the dragon. Only the player who shapeshifts sees the flash: it would get in the others' way.</summary>
    public static void Show(Creature creature, DragonCard dragon)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(creature) is not { } node) return;
        var model = FindModel(node);
        var scene = DragonPreloader.Get(dragon.ModelPath);
        if (!LocalContext.IsMe(creature.Player))
        {
            Swap(node, model, scene, false);
            return;
        }

        var flash = new ColorRect
        {
            Color = FlashColor with { A = 0f },
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        flash.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var layer = new CanvasLayer { Layer = FlashLayer };
        layer.AddChild(flash);
        // With the model: gone with it if the fight is left halfway
        (model ?? node.Visuals).AddChild(layer);

        var tween = layer.CreateTween();
        tween.TweenProperty(flash, "color:a", 1f, FlashIn);
        tween.TweenCallback(Callable.From(() =>
        {
            // He may have reverted already: combat just ended
            if (model != null ? model.GetNodeOrNull(AuraName) == null : !creature.HasPower<ShapeshiftedPower>()) return;
            Swap(node, model, scene, true);
        }));
        tween.TweenInterval(FlashHold);
        tween.TweenProperty(flash, "color:a", 0f, FlashOut).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(layer.QueueFree));
    }

    /// <summary>How long the dragon's ultimate still lasts, in seconds. 0 when it isn't playing it.</summary>
    public static float UltimateTimeLeft(Creature creature)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(creature) is not { } node) return 0f;
        return FindModel(node) is { } model ? model.Call("ultimate_time_left").AsSingle() : DragonStandIn.UltimateTimeLeft(node);
    }

    /// <summary>Nothing happens if he isn't a dragon, or about to be.</summary>
    public static void Revert(Creature creature)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(creature) is not { } node) return;
        if (FindModel(node) is not { } model)
        {
            DragonStandIn.Remove(node);
            return;
        }
        RemoveAura(model);
        model.Call("revert");
    }

    private static void Swap(NCreature node, Node? model, PackedScene scene, bool atOnce)
    {
        if (model == null)
        {
            DragonStandIn.Show(node, scene);
            return;
        }
        RemoveAura(model);
        model.Call("shapeshift", scene, atOnce);
    }

    private static void RemoveAura(Node model)
    {
        if (model.GetNodeOrNull(AuraName) is not { } aura) return;
        // Right away: its name is how the swap knows it's still wanted
        model.RemoveChild(aura);
        aura.QueueFree();
    }

    /// <summary>Embers rising from his feet.</summary>
    private static CpuParticles2D Sparks(Sprite2D model)
    {
        var fade = new Gradient { Offsets = [0f, 0.3f, 1f], Colors = [AuraColor with { A = 0f }, AuraColor, AuraColor with { A = 0f }] };
        return new CpuParticles2D
        {
            Position = model.Call("feet_position").AsVector2(),
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            Amount = 45,
            Lifetime = 0.7,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(190f, 30f),
            Direction = Vector2.Up,
            Spread = 8f,
            Gravity = new Vector2(0f, -600f),
            InitialVelocityMin = 300f,
            InitialVelocityMax = 800f,
            ScaleAmountMin = 5f,
            ScaleAmountMax = 13f,
            ColorRamp = fade,
        };
    }

    private static Node? FindModel(Creature creature) =>
        NCombatRoom.Instance?.GetCreatureNode(creature) is { } node ? FindModel(node) : null;

    private static Node? FindModel(Node node) =>
        node.HasMethod("shapeshift") ? node : node.GetChildren().Select(FindModel).FirstOrDefault(found => found != null);
}
