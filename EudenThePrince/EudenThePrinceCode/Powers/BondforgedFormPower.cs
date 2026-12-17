using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Energy and cards at the start of each of the owner's turns. The amount is the cards.</summary>
public class BondforgedFormPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(0)];

    public void AddEnergy(decimal energy) => DynamicVars.Energy.BaseValue += energy;

    public override async Task AfterEnergyReset(Player player)
    {
        if (player != Owner.Player) return;
        Flash();
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, player);
    }

    public override decimal ModifyHandDraw(Player player, decimal count) => player == Owner.Player ? count + Amount : count;
}
