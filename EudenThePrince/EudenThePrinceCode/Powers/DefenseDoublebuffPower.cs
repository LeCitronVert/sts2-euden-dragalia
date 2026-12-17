using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>The owner gets X% of the Block they gain as Life Shield too.</summary>
public class DefenseDoublebuffPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<LifeShieldPower>()];

    public override async Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
    {
        var lifeShield = Math.Floor(amount * Amount / 100m);
        if (creature != Owner || lifeShield <= 0m) return;
        Flash();
        await PowerCmd.Apply<LifeShieldPower>(new ThrowingPlayerChoiceContext(), Owner, lifeShield, Owner, null);
    }
}
