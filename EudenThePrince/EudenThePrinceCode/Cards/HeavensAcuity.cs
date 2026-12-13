using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Never less than 0 Block.</summary>
public class HeavensAcuity() : EudenThePrinceCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const decimal Loss = 2m;

    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(10m),
        new CalculationExtraVar(-Loss),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier(static (card, _) =>
            Math.Min(AttacksPlayed(card), card.DynamicVars.CalculationBase.BaseValue / Loss)),
        new DynamicVar("Loss", Loss),
    ];

    private static int AttacksPlayed(CardModel card) => CombatManager.Instance.History.CardPlaysFinished.Count(entry =>
        entry.HappenedThisTurn(card.CombatState) && entry.CardPlay.Card.Type == CardType.Attack && entry.CardPlay.Card.Owner == card.Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        var block = DynamicVars.CalculatedBlock;
        await CreatureCmd.GainBlock(Owner.Creature, block.Calculate(null), block.Props, cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(3m);
}
