using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>
/// A Dragon the Prince can shapeshift into. Never played: it waits in the <see cref="DragonPile"/> until it's chosen
/// with the Dragon Gauge (<see cref="Shapeshifting"/>). An upgraded Dragon gives upgraded cards.
/// </summary>
public abstract class DragonCard(CardRarity rarity) : EudenThePrinceCard(0, CardType.Power, rarity, TargetType.Self)
{
    /// <summary>The canonical Dragon Ability it gives.</summary>
    public abstract CardModel Ability { get; }

    /// <summary>The canonical Dragon Ultimate it gives.</summary>
    public abstract CardModel Ultimate { get; }

    /// <summary>Its 3D model's scene (scenes/dragon_visuals.gd).</summary>
    public abstract string ModelPath { get; }

    /// <summary>Its face on the Dragon Gauge, a square image.</summary>
    public abstract string GaugePortraitPath { get; }

    /// <summary>Its Pact, if it's this one: additional damage for its owner's Attacks (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactAttackDamage => 0m;

    /// <summary>Its Pact, if it's this one: Burn applied by its owner's Attacks (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactAttackBurn => 0m;

    /// <summary>Its Pact, if it's this one: Paralysis applied by its owner's Attacks (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactAttackParalysis => 0m;

    /// <summary>Its Pact, if it's this one: Poison applied by its owner's Attacks (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactAttackPoison => 0m;

    /// <summary>Its Pact, if it's this one: Block its owner's Attacks give them (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactAttackBlock => 0m;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.Dragon, DragonKeywords.Pact];
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;
    protected override bool IsPlayable => false;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard(Ability, IsUpgraded), HoverTipFactory.FromCard(Ultimate, IsUpgraded)];

    /// <summary>New copies of its Dragon Ability and Dragon Ultimate, then Cancel Shapeshift, for its owner.</summary>
    public IReadOnlyList<CardModel> CreateSkills(ICombatState combat) =>
        new[] { Ability, Ultimate }.Select(canonical =>
        {
            var card = combat.CreateCard(canonical, Owner);
            if (IsUpgraded)
            {
                card.UpgradeInternal();
                card.FinalizeUpgradeInternal();
            }
            return card;
        }).Append(combat.CreateCard(ModelDb.Card<CancelShapeshift>(), Owner)).ToList();

    protected override void OnUpgrade()
    {
        // Only upgrades the cards it gives
    }
}
