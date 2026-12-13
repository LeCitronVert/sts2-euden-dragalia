using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Relics;

/// <summary><see cref="ShiningPact"/>'s upgrade. Any enemy's death counts.</summary>
public class BrilliantDragalia() : DragonEnergyRelic(2m)
{
    private const string KillEnergyVar = "KillDragonEnergy";

    protected override IEnumerable<DynamicVar> CanonicalVars => [.. base.CanonicalVars, new DynamicVar(KillEnergyVar, 5m)];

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
}
