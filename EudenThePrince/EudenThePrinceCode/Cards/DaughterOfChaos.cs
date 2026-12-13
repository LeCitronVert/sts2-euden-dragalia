using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class DaughterOfChaos() : EudenThePrinceCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<DaughterOfChaosPower>(3m), new DynamicVar("Reduction", DaughterOfChaosPower.Reduction)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await PowerCmd.Apply<DaughterOfChaosPower>(choiceContext, Owner.Creature,
            DynamicVars[nameof(DaughterOfChaosPower)].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
