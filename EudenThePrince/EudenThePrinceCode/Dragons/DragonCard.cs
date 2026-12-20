using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>
/// A Dragon the Prince can shapeshift into. Never played: it waits in the <see cref="DragonPile"/> until it's chosen
/// with the Dragon Gauge (<see cref="Shapeshifting"/>), which Exhausts it.
/// It can be upgraded any number of times, and is named "Name Lv. X" (Lv. 1 is the base one). A deck only keeps one copy of each:
/// another one upgrades it instead. Each level gives 1 more to its Pact and Sigil, and some upgrade the cards it gives.
/// </summary>
public abstract class DragonCard(CardRarity rarity) : EudenThePrinceCard(0, CardType.Power, rarity, TargetType.Self)
{
    /// <summary>Highest level (the save format stores upgrades on 8 bits).</summary>
    private const int MaxLevel = 100;

    /// <summary>From this level, the Dragon Ability it gives is upgraded.</summary>
    private const int AbilityUpgradeLevel = 3;

    /// <summary>From this level, the Dragon Ultimate it gives is upgraded.</summary>
    private const int UltimateUpgradeLevel = 5;

    public int Level => CurrentUpgradeLevel + 1;

    public override int MaxUpgradeLevel => MaxLevel - 1;

    public override string Title => IsUpgraded ? $"{TitleLocString.GetFormattedText()} Lv. {Level}" : base.Title;

    /// <summary>
    /// The canonical Dragon Ability it gives. Another Dragon Ultimate for <see cref="Elysium"/>. Null for a Dragon nobody
    /// becomes (<see cref="IsShapeshift"/>).
    /// </summary>
    public abstract CardModel? Ability { get; }

    /// <summary>The canonical Dragon Ultimate it gives. Null for a Dragon nobody becomes.</summary>
    public abstract CardModel? Ultimate { get; }

    /// <summary>Whether choosing it shapeshifts its owner. If not, <see cref="InsteadOfShapeshifting"/> happens.</summary>
    public virtual bool IsShapeshift => true;

    /// <summary>What choosing it does when its owner doesn't become it.</summary>
    public virtual Task InsteadOfShapeshifting(PlayerChoiceContext choiceContext) => Task.CompletedTask;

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

    /// <summary>Its Pact, if it's this one: Gold its owner's Attacks give them (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactAttackGold => 0m;

    /// <summary>Its Pact, if it's this one: how much more damage its owner's Attacks deal to enemies with Block, in % (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactBlockedDamage => 0m;

    /// <summary>Its Pact, if it's this one: Poison all enemies get at the end of its owner's turn (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactTurnPoison => 0m;

    /// <summary>Its Pact, if it's this one: Charges for each debuff its owner applies to an enemy (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactDebuffCharges => 0m;

    /// <summary>Its Pact, if it's this one: the Strength and Dexterity it counts for (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactStrength => 0m;

    /// <summary>Its Pact, if it's this one: Life Shield its owner's Attacks give them (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactAttackLifeShield => 0m;

    /// <summary>Its Pact, if it's this one: Gauge Shredder and Gauge Punisher at the end of its owner's turn, in % (<see cref="Shapeshifting"/>).</summary>
    public virtual decimal PactTurnGauge => 0m;

    /// <summary>Its Pact, if it's this one: the Points its owner gains for a good attack or defense (<see cref="UrielsPoints"/>).</summary>
    public virtual decimal PactPoints => 0m;

    /// <summary>Its Pact, if it's this one: Vigor for each buff or debuff its owner gains (<see cref="Dragons.PactVigor"/>).</summary>
    public virtual decimal PactPowerVigor => 0m;

    /// <summary>Whether its Pact replaces the other Dragons' ones.</summary>
    public virtual bool DisablesOtherPacts => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.Dragon, DragonKeywords.Pact];
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;
    protected override bool IsPlayable => false;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        new[] { Ability, Ultimate }.OfType<CardModel>().Select(canonical => HoverTipFactory.FromCard(canonical, GivesUpgraded(canonical)));

    /// <summary>New copies of its Dragon Ability and Dragon Ultimate, then Cancel Shapeshift, for its owner.</summary>
    public IReadOnlyList<CardModel> CreateSkills(ICombatState combat) =>
    [
        .. new[] { Ability, Ultimate }.OfType<CardModel>().Select(canonical => CreateSkill(canonical, combat)),
        combat.CreateCard(ModelDb.Card<CancelShapeshift>(), Owner),
    ];

    /// <summary>A new copy of one of its two cards, upgraded if the Dragon's level is high enough.</summary>
    public CardModel CreateSkill(CardModel canonical, ICombatState combat)
    {
        var card = combat.CreateCard(canonical, Owner);
        if (GivesUpgraded(canonical))
        {
            card.UpgradeInternal();
            card.FinalizeUpgradeInternal();
        }
        return card;
    }

    /// <summary>Whether its level upgrades this one of its two cards. Some can't be upgraded.</summary>
    private bool GivesUpgraded(CardModel canonical) =>
        canonical.MaxUpgradeLevel > 0 && Level >= UpgradeLevelOf(canonical);

    private static int UpgradeLevelOf(CardModel canonical) => canonical.Keywords.Contains(DragonKeywords.DragonUltimate) ? UltimateUpgradeLevel : AbilityUpgradeLevel;

    /// <summary>The "+" after its cards' names: {AbilityPlus} and {UltimatePlus}. Green when previewing the upgrade that adds it.</summary>
    protected override void AddExtraArgsToDescription(LocString description)
    {
        description.Add("AbilityPlus", Plus(Ability));
        description.Add("UltimatePlus", Plus(Ultimate));
    }

    private string Plus(CardModel? canonical)
    {
        if (canonical == null || !GivesUpgraded(canonical)) return "";
        return UpgradePreviewType.IsPreview() && Level == UpgradeLevelOf(canonical) ? "[green]+[/green]" : "+";
    }

    /// <summary>A Dragon's only values are its Pact's and its Sigil's.</summary>
    protected override void OnUpgrade()
    {
        foreach (var value in DynamicVars.Values) value.UpgradeValueBy(1m);
    }

    /// <summary>Another copy doesn't join the deck: see <see cref="AfterAddToDeckPrevented"/>.</summary>
    public override bool ShouldAddToDeck(CardModel card) =>
        card == this || card.Id != Id || card.Owner != Owner || Pile?.Type != PileType.Deck;

    /// <summary>It merges into this one, with the levels it already had.</summary>
    public override Task AfterAddToDeckPrevented(CardModel card)
    {
        for (var i = 0; i <= card.CurrentUpgradeLevel && IsUpgradable; i++) CardCmd.Upgrade(this);
        return Task.CompletedTask;
    }

    /// <summary>The player's copy of this Dragon in their deck, if this one is another: it would merge into it.</summary>
    public static DragonCard? OwnedCopy(Player player, CardModel card) =>
        card is DragonCard ? player.Deck.Cards.OfType<DragonCard>().FirstOrDefault(owned => owned.Id == card.Id && owned != card) : null;
}
