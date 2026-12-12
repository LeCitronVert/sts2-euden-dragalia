using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Relics;

/// <summary><see cref="ShiningPact"/>'s upgrade. Taking damage means losing HP, and any enemy's death counts.</summary>
public class BrilliantDragalia : EudenThePrinceRelic
{
    private const string EnergyVar = "DragonEnergy";
    private const string KillEnergyVar = "KillDragonEnergy";

    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(EnergyVar, 2m), new DynamicVar(KillEnergyVar, 5m)];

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

#if STS2_BETA
    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
#else
    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented,
        float deathAnimLength)
#endif
    {
        if (creature.Side == CombatSide.Enemy && !wasRemovalPrevented) Gain(KillEnergyVar);
        return Task.CompletedTask;
    }

    private void Gain(string variable) => Shapeshifting.GainEnergy(Owner, DynamicVars[variable].BaseValue);
}
