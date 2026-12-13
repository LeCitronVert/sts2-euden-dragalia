using Godot;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>A fiery glow around a model (shaders/shapeshift_aura.gdshader). Drawn from its own picture, so it follows every move.</summary>
public static class ModelAura
{
    private const float Growth = 0.6f;

    /// <summary>Grows around the model until <see cref="Remove"/>. Particles can be added to it.</summary>
    public static Sprite2D Add(Sprite2D model, string name, Color inner, Color outer)
    {
        Remove(model, name);
        var material = new ShaderMaterial
        {
            Shader = GD.Load<Shader>(Path.Join(MainFile.ResPath, "shaders", "shapeshift_aura.gdshader")),
        };
        material.SetShaderParameter("inner_color", inner);
        material.SetShaderParameter("outer_color", outer);
        material.SetShaderParameter("power", 0f);
        var aura = new Sprite2D
        {
            Name = name,
            Texture = model.Texture,
            Material = material,
            ShowBehindParent = true,
        };
        model.AddChild(aura);
        aura.CreateTween()
            .TweenMethod(Callable.From<float>(power => material.SetShaderParameter("power", power)), 0f, 1f, Growth)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        return aura;
    }

    public static void Remove(Node model, string name)
    {
        if (model.GetNodeOrNull(name) is not { } aura) return;
        // Right away: another one may take its name, and the shapeshift looks for it
        model.RemoveChild(aura);
        aura.QueueFree();
    }
}
