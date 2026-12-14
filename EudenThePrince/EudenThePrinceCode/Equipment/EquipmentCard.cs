using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace EudenThePrince.EudenThePrinceCode.Equipment;

/// <summary>A card that is never played: it's in the <see cref="EquipmentPile"/> during combat, where it always works.</summary>
public abstract class EquipmentCard(int cost, CardRarity rarity) : EudenThePrinceCard(cost, CardType.Power, rarity, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [PrinceKeywords.Equipment];
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;
    protected override bool IsPlayable => false;

    /// <summary>What it does before the first turn, if anything (see <see cref="EquipmentStart"/>).</summary>
    public virtual Task OnCombatStart() => Task.CompletedTask;
}
