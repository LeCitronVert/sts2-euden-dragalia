using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Relics;

/// <summary>The starter. Each hit on each enemy counts as dealing damage, blocked or not.</summary>
public class ShiningPact : EudenThePrinceRelic
{
    private const string EnergyVar = "DragonEnergy";

    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(EnergyVar, 1m)];

    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<BrilliantDragalia>();

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer == Owner.Creature && target.Side == CombatSide.Enemy && result.TotalDamage > 0)
            Shapeshifting.GainEnergy(Owner, DynamicVars[EnergyVar].BaseValue);
        return Task.CompletedTask;
    }
}
