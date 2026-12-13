using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class BladeFormation() : EudenThePrinceCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    private const string AttacksVar = "Attacks";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(AttacksVar, 1m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await PowerCmd.Apply<BladeFormationPower>(choiceContext, Owner.Creature, DynamicVars[AttacksVar].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars[AttacksVar].UpgradeValueBy(1m);
}
