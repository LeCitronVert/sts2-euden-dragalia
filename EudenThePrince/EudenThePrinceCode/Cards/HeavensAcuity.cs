using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>More Block for each Attack still in hand: best before playing them.</summary>
public class HeavensAcuity() : EudenThePrinceCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const decimal PerAttack = 2m;

    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(6m),
        new CalculationExtraVar(PerAttack),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier(static (card, _) => AttacksInHand(card)),
        new DynamicVar("PerAttack", PerAttack),
    ];

    private static int AttacksInHand(CardModel card) =>
        PileType.Hand.GetPile(card.Owner).Cards.Count(other => other.Type == CardType.Attack);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        var block = DynamicVars.CalculatedBlock;
        await CreatureCmd.GainBlock(Owner.Creature, block.Calculate(null), block.Props, cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(3m);
}
