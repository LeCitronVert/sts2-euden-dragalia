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
    private static readonly string BondforgedModelPath = Path.Join(MainFile.ResPath, "models", "bondforged", "c100001_14.fbx");
    /// <summary>A village boy in his colours (tools/recolor_village_boy.py).</summary>
    private static readonly string NewFormModelPath = Path.Join(MainFile.ResPath, "models", "new_form", "c120019_01.fbx");

    private const string AuraName = "ShapeshiftAura";

    private static readonly Color AuraColor = new("ffc21f");
    private static readonly Color AuraInnerColor = new("ffe666");
    private static readonly Color AuraOuterColor = new("ff9e05");
    private static readonly Color FlashColor = new("fffbe6");

    private const float FlashIn = 0.1f;
    private const float FlashHold = 0.08f;
    private const float FlashOut = 0.5f;
    /// <summary>Over all of the game's interface.</summary>
    private const int FlashLayer = 100;

    /// <summary>Starts the aura, which stays until the swap.</summary>
    public static void Charge(Creature creature)
    {
        if (FindModel(creature) is Sprite2D model)
            ModelAura.Add(model, AuraName, AuraInnerColor, AuraOuterColor).AddChild(Sparks(model));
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

        // With the model: gone with it if the fight is left halfway
        Flash(model ?? node.Visuals, () =>
        {
            // He may have reverted already: combat just ended
            if (model != null ? model.GetNodeOrNull(AuraName) == null : !creature.HasPower<ShapeshiftedPower>()) return;
            Swap(node, model, scene, true);
        });
    }

    /// <summary>The Prince looks like his Bondforged self for the rest of the fight.</summary>
    public static void Bondforge(Creature creature) => ChangeModel(creature, BondforgedModelPath);

    /// <summary>The same with his New Form.</summary>
    public static void EnterNewForm(Creature creature) => ChangeModel(creature, NewFormModelPath);

    /// <summary>
    /// Another model of the Prince, behind the same flash, without interrupting what he's doing. Nothing happens for another
    /// character.
    /// </summary>
    private static void ChangeModel(Creature creature, string path)
    {
        if (FindModel(creature) is not { } model) return;
        var scene = DragonPreloader.Get(path);
        if (LocalContext.IsMe(creature.Player)) Flash(model, Swap);
        else Swap();

        void Swap() => model.Call("change_model", scene);
    }

    /// <summary>A white screen that hides a change.</summary>
    private static void Flash(Node host, Action change)
    {
        var flash = new ColorRect
        {
            Color = FlashColor with { A = 0f },
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        flash.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var layer = new CanvasLayer { Layer = FlashLayer };
        layer.AddChild(flash);
        host.AddChild(layer);

        var tween = layer.CreateTween();
        tween.TweenProperty(flash, "color:a", 1f, FlashIn);
        tween.TweenCallback(Callable.From(change));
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

    /// <summary>The dragon shown in a player's place (scenes/dragon_visuals.gd). Null when there's none.</summary>
    public static Node2D? FindDragon(Creature creature)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(creature) is not { } node) return null;
        return FindModel(node) is { } model ? model.Call("current_dragon").As<Node2D>() : DragonStandIn.Find(node);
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

    private static void RemoveAura(Node model) => ModelAura.Remove(model, AuraName);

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

    /// <summary>The Prince's model (scenes/prince_visuals.gd). Null for another character, or out of a combat room.</summary>
    public static Node? FindModel(Creature creature) =>
        NCombatRoom.Instance?.GetCreatureNode(creature) is { } node ? FindModel(node) : null;

    /// <summary>The same, in visuals that may not be a creature's.</summary>
    public static Node? FindModel(Node node) =>
        node.HasMethod("shapeshift") ? node : node.GetChildren().Select(FindModel).FirstOrDefault(found => found != null);
}
