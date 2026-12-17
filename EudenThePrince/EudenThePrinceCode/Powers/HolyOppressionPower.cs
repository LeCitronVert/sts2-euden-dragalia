using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>How much of the owner's Gauge Shredder and Gauge Punisher goes away once the next Break ends, whichever enemy it is.</summary>
public class HolyOppressionPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GaugeShredderPower>(), HoverTipFactory.FromPower<GaugePunisherPower>(), HoverTipFactory.FromPower<BreakPower>()];

    /// <summary>An enemy recovered, or died while it was in Break.</summary>
    public static async Task BreakEnded()
    {
        if (CombatManager.Instance.DebugOnlyGetState() is not { } combat) return;
        foreach (var player in combat.PlayerCreatures.ToList())
        {
            if (player.GetPower<HolyOppressionPower>() is { } power) await power.End();
        }
    }

    private async Task End()
    {
        var (owner, amount, context) = (Owner, Amount, new ThrowingPlayerChoiceContext());
        Flash();
        await PowerCmd.Remove(this);
        await PowerCmd.Apply<GaugeShredderPower>(context, owner, -amount, owner, null);
        await PowerCmd.Apply<GaugePunisherPower>(context, owner, -amount, owner, null);
    }
}
