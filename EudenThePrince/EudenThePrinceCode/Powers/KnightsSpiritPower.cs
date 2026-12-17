using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>The other players get X% of the Block and the healing its owner gets, as Life Shield.</summary>
public class KnightsSpiritPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>Whether the owner gets it too.</summary>
    protected virtual bool IncludesOwner => false;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<LifeShieldPower>()];

    public override Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource) =>
        creature == Owner ? Share(amount) : Task.CompletedTask;

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta) =>
        creature == Owner && delta > 0m ? Share(delta) : Task.CompletedTask;

    private async Task Share(decimal gained)
    {
        var lifeShield = Math.Floor(gained * Amount / 100m);
        if (lifeShield <= 0m || Owner.CombatState is not { } combat) return;
        var players = combat.PlayerCreatures.Where(player => player.IsAlive && (IncludesOwner || player != Owner)).ToList();
        if (players.Count == 0) return;
        Flash();
        await PowerCmd.Apply<LifeShieldPower>(new ThrowingPlayerChoiceContext(), players, lifeShield, Owner, null);
    }
}
