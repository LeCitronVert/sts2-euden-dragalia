using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// The bar of a player's <see cref="DragonGauge"/>, lying down under their health bar in multiplayer's list of players: the
/// only one the others can see. In combat only, with the same colours.
/// </summary>
public sealed class MiniDragonGauge
{
    // Under the 15 px high health bar, and above the next player
    private const float Top = 15f;
    private const float Height = 10f;
    private const float SideInset = 3f;
    private const float Border = 2f;
    private const float SegmentGap = 2f;

    private readonly record struct State(decimal Value, int Capacity, DragonGauge.Mode Mode);

    public Control Root { get; }

    private readonly Player _player;
    private State _state;

    public MiniDragonGauge(Player player, NHealthBar healthBar)
    {
        _player = player;
        // As wide as the health bar, which follows the max HP
        Root = new Control
        {
            Name = "EudenMiniDragonGauge",
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorRight = 1f,
            OffsetLeft = SideInset,
            OffsetTop = Top,
            OffsetRight = -SideInset,
            OffsetBottom = Top + Height,
        };
        Root.Draw += Draw;
        healthBar.HpBarContainer.AddChild(Root);
        // Behind the HP number, which is taller than the health bar
        healthBar.HpBarContainer.MoveChild(Root, 0);
    }

    /// <summary>Every frame.</summary>
    public void Update()
    {
        if (!GodotObject.IsInstanceValid(Root)) return;

        Root.Visible = CombatManager.Instance.IsInProgress && DragonGauge.IsUsedBy(_player);
        if (!Root.Visible) return;

        var (value, capacity, mode) = DragonGauge.ReadBar(_player);
        var state = new State(value, capacity, mode);
        if (state == _state) return;
        _state = state;
        Root.QueueRedraw();
    }

    private void Draw()
    {
        Root.DrawRect(new Rect2(Vector2.Zero, Root.Size), DragonGauge.Frame);

        // From left to right
        var count = DragonGauge.SegmentCount(_state.Capacity);
        var width = DragonGauge.SegmentSize(Root.Size.X - 2f * Border - (count - 1) * SegmentGap, _state.Capacity);
        var height = Root.Size.Y - 2f * Border;
        for (var i = 0; i < count; i++)
        {
            var corner = new Vector2(Border + i * (width + SegmentGap), Border);
            var filled = Math.Clamp(((float)_state.Value - i * DragonGauge.SegmentPercent) / DragonGauge.SegmentPercent, 0f, 1f);
            Root.DrawRect(new Rect2(corner, width * DragonGauge.SegmentPart(i, _state.Capacity), height), DragonGauge.Track);
            if (filled > 0f) Root.DrawRect(new Rect2(corner, width * filled, height), DragonGauge.SegmentColor(_state.Mode, filled));
        }
    }
}
