using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Relics;

/// <summary>
/// The Prince's starter relics: Dragon Energy when he deals or takes damage. Each hit on each enemy counts as dealing damage,
/// blocked or not. Taking damage means losing HP.
/// </summary>
public abstract class DragonEnergyRelic(decimal energy) : EudenThePrinceRelic
{
    private const string EnergyVar = "DragonEnergy";

    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(EnergyVar, energy)];

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer == Owner.Creature && target.Side == CombatSide.Enemy && result.TotalDamage > 0) Gain(EnergyVar);
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner.Creature && result.UnblockedDamage > 0 && CombatManager.Instance.IsInProgress) Gain(EnergyVar);
        return Task.CompletedTask;
    }

    protected void Gain(string variable) => Shapeshifting.GainEnergy(Owner, DynamicVars[variable].BaseValue);
}
