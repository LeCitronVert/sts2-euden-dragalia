using EudenThePrince.EudenThePrinceCode.Powers;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>The Life Shield: a small yellow bar just above the health bar, on the same scale as the HP.</summary>
public static class LifeShieldBar
{
    private const string NodeName = "EudenLifeShieldBar";

    private static readonly Color Frame = new("2b1d05");
    private static readonly Color Fill = new("ffd83a");

    private const float Height = 7f;
    private const float Border = 1.5f;
    /// <summary>Between the health bar's container and its HP, on each side.</summary>
    private const float Inset = 5f;

    public static void Refresh(NHealthBar healthBar, Creature creature)
    {
        if (healthBar.HpBarContainer is not { } container) return;
        var bar = container.GetNodeOrNull<Control>(NodeName);
        var shield = creature.CurrentHp > 0 ? creature.GetPowerAmount<LifeShieldPower>() : 0;
        if (shield <= 0)
        {
            if (bar != null) bar.Visible = false;
            return;
        }

        bar ??= Create(container);
        bar.Visible = true;
        // As long as the same amount of HP, and never longer than the whole bar
        var part = Math.Min((float)shield / Math.Max(creature.MaxHp, 1), 1f);
        bar.AnchorRight = part;
        bar.OffsetLeft = Inset - Border;
        bar.OffsetRight = Inset - 2f * Inset * part + Border;
    }

    private static Control Create(Control container)
    {
        var bar = new ColorRect
        {
            Name = NodeName,
            Color = Frame,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            OffsetTop = -Height,
            OffsetBottom = 0f,
        };
        bar.AddChild(new ColorRect
        {
            Color = Fill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            OffsetLeft = Border,
            OffsetTop = Border,
            OffsetRight = -Border,
            OffsetBottom = -Border,
        });
        container.AddChild(bar);
        // Behind the HP number and the Block, which are taller than the health bar
        container.MoveChild(bar, 0);
        return bar;
    }
}
