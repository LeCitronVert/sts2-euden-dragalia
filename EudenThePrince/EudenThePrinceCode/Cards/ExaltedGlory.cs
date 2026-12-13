using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.ExaltedGlories;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>The gauge it readies is in <see cref="ExaltedGloryCharge"/>. Another one lets everybody add cards to their pile.</summary>
public class ExaltedGlory() : EudenThePrinceCard(3, CardType.Power, CardRarity.Rare, TargetType.AllAllies)
{
    private const int MaxCards = 3;

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    public override int MaxUpgradeLevel => 0;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(MaxCards)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DragonHastePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        ExaltedGloryCharge.Ready(Owner);
        foreach (var player in combat.Players.Where(player => player.Creature.IsAlive).ToList())
        {
            var cards = Candidates(player);
            if (cards.Count == 0 || ExaltedGloryPile.For(player) is not { } pile) continue;
            var prompt = new LocString("static_hover_tips", "EUDENTHEPRINCE-EXALTED_GLORY.choose");
            var prefs = new CardSelectorPrefs(prompt, 0, DynamicVars.Cards.IntValue);
            var chosen = (await CardSelectCmd.FromSimpleGrid(choiceContext, cards, player, prefs)).ToList();
            if (chosen.Count > 0) await CardPileCmd.Add(chosen, pile);
        }
    }

    /// <summary>What the player can send there. The Draw Pile is sorted, as when looking at it: its order is a secret.</summary>
    private static List<CardModel> Candidates(Player player) =>
        new[] { PileType.Hand, PileType.Draw, PileType.Discard, PileType.Exhaust }
            .SelectMany(type => type == PileType.Draw
                ? type.GetPile(player).Cards.OrderBy(card => card.Rarity).ThenBy(card => card.Id.Entry, StringComparer.Ordinal)
                : type.GetPile(player).Cards.AsEnumerable())
            .Where(card => !card.Keywords.Contains(CardKeyword.Unplayable) && !DragonKeywords.IsDragonSkill(card)).ToList();
}
