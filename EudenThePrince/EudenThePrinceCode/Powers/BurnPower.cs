using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// Each time its owner hits with an attack, it takes that much damage, then loses 1 Burn. A hit on several creatures counts
/// once (see <see cref="Patches.BurnPatch"/>).
/// </summary>
public class BurnPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public async Task AfterHit(PlayerChoiceContext choiceContext)
    {
        Flash();
        await CreatureCmd.Damage(choiceContext, Owner, Amount, ValueProp.Unpowered, null, null, null);
        if (Owner.IsAlive) await PowerCmd.Decrement(this);
    }
}
