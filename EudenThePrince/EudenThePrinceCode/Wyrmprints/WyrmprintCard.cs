using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace EudenThePrince.EudenThePrinceCode.Wyrmprints;

/// <summary>A card that is never played: it's in the <see cref="WyrmprintPile"/> during combat, where it always works.</summary>
public abstract class WyrmprintCard(int cost, CardRarity rarity) : EudenThePrinceCard(cost, CardType.Power, rarity, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [PrinceKeywords.Wyrmprint];
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;
    protected override bool IsPlayable => false;

    /// <summary>What it does before the first turn, if anything (see <see cref="WyrmprintEvents"/>).</summary>
    public virtual Task OnCombatStart() => Task.CompletedTask;

    /// <summary>At the start of each of its owner's turns, once they drew their cards.</summary>
    public virtual Task OnTurnStart(PlayerChoiceContext choiceContext) => Task.CompletedTask;

    /// <summary>When its owner's HP changed, or the Shapeshift Gauge lost some instead.</summary>
    public virtual Task OnHpChanged() => Task.CompletedTask;

    /// <summary>When its owner went back to their normal form.</summary>
    public virtual Task OnRevert() => Task.CompletedTask;

    /// <summary>When the fight is over, with its owner alive or revived.</summary>
    public virtual Task OnCombatEnd() => Task.CompletedTask;

    /// <summary>When an enemy entered Break during its owner's turn.</summary>
    public virtual Task OnEnemyBreak(PlayerChoiceContext choiceContext) => Task.CompletedTask;
}
