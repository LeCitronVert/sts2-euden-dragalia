using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>Golden sparks darting in every direction around the Prince during his Overdrive. Nothing for other characters.</summary>
public static class OverdriveAura
{
    private const string Name = "OverdriveAura";

    private static readonly Color Gold = new("ffd23c");
    private static readonly Color PaleGold = new("fff3b0");

    public static void Show(Creature creature)
    {
        if (ShapeshiftVisuals.FindModel(creature) is not Sprite2D model) return;
        ModelAura.Remove(model, Name);
        model.AddChild(Sparks(model));
    }

    public static void Remove(Creature creature)
    {
        if (ShapeshiftVisuals.FindModel(creature) is { } model) ModelAura.Remove(model, Name);
    }

    private static CpuParticles2D Sparks(Sprite2D model) => new()
    {
        Name = Name,
        Position = model.Call("feet_position").AsVector2() + new Vector2(0f, -230f),
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
        Amount = 70,
        Lifetime = 0.55,
        LifetimeRandomness = 0.6,
        Randomness = 1f,
        EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
        EmissionRectExtents = new Vector2(170f, 230f),
        Spread = 180f,
        Gravity = Vector2.Zero,
        InitialVelocityMin = 150f,
        InitialVelocityMax = 900f,
        // Each one turns its own way, then stops
        TangentialAccelMin = -3500f,
        TangentialAccelMax = 3500f,
        RadialAccelMin = -1500f,
        RadialAccelMax = 1500f,
        DampingMin = 200f,
        DampingMax = 1200f,
        ScaleAmountMin = 4f,
        ScaleAmountMax = 12f,
        ColorRamp = new Gradient { Offsets = [0f, 0.6f, 1f], Colors = [PaleGold, Gold, Gold with { A = 0f }] },
    };
}
