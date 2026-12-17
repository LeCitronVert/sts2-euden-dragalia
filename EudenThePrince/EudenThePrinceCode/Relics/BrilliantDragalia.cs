using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Relics;

/// <summary>
/// <see cref="ShiningPact"/>'s upgrade: its owner's cards give Dragon Energy too. The hand going away at the end of the turn isn't
/// discarding, like for the game's own effects.
/// </summary>
public class BrilliantDragalia() : DragonEnergyRelic(2m)
{
    private const string CardEnergyVar = "CardDragonEnergy";

    protected override IEnumerable<DynamicVar> CanonicalVars => [.. base.CanonicalVars, new DynamicVar(CardEnergyVar, 1m)];

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner == Owner) Gain(CardEnergyVar);
        return Task.CompletedTask;
    }

    public override Task AfterCardDiscarded(PlayerChoiceContext choiceContext, CardModel card)
    {
        if (card.Owner == Owner) Gain(CardEnergyVar);
        return Task.CompletedTask;
    }
}
