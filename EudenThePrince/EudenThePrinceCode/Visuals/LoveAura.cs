using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>A pink glow with hearts floating around the Prince, while <see cref="Cards.LovesLiberation"/> gives everything. Nothing for other characters.</summary>
public static class LoveAura
{
    private const string Name = "LoveAura";

    private static readonly Color Inner = new("ffd0ea");
    private static readonly Color Outer = new("ff3f9e");

    public static void Show(Creature creature)
    {
        if (ShapeshiftVisuals.FindModel(creature) is Sprite2D model) ModelAura.Add(model, Name, Inner, Outer).AddChild(Hearts(model));
    }

    public static void Remove(Creature creature)
    {
        if (ShapeshiftVisuals.FindModel(creature) is { } model) ModelAura.Remove(model, Name);
    }

    private static CpuParticles2D Hearts(Sprite2D model) => new()
    {
        Texture = GD.Load<Texture2D>(Path.Join(MainFile.ResPath, "images", "vfx", "heart.png")),
        // Around his chest
        Position = model.Call("feet_position").AsVector2() + new Vector2(0f, -250f),
        Amount = 26,
        Lifetime = 1.5,
        Preprocess = 0.5,
        EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
        EmissionRectExtents = new Vector2(330f, 220f),
        Direction = Vector2.Up,
        Spread = 25f,
        Gravity = new Vector2(0f, -60f),
        InitialVelocityMin = 60f,
        InitialVelocityMax = 190f,
        AngleMin = -25f,
        AngleMax = 25f,
        ScaleAmountMin = 0.4f,
        ScaleAmountMax = 1.1f,
        ColorRamp = new Gradient { Offsets = [0f, 0.2f, 0.7f, 1f], Colors = [new Color(1f, 1f, 1f, 0f), Colors.White, Colors.White, new Color(1f, 1f, 1f, 0f)] },
    };
}
