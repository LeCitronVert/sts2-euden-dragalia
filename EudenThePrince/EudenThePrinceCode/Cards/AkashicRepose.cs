using EudenThePrince.EudenThePrinceCode.Overdrive;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class AkashicRepose() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0m),
        new CalculationExtraVar(1m),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier(static (card, _) => AttacksInHand(card.Owner).Sum(DamageOf)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    private static List<CardModel> AttacksInHand(Player player) =>
        PileType.Hand.GetPile(player).Cards.Where(card => card.Type == CardType.Attack).ToList();

    /// <summary>The number on the card, for one hit. 0 when it has none.</summary>
    private static decimal DamageOf(CardModel card)
    {
        if (card.CombatState is not { } combat || OverdriveForecast.DamageOf(card, null) is not var (damage, props, dealer)) return 0m;
        return Math.Floor(Math.Max(0m, Hook.ModifyDamage(card.Owner.RunState, combat, null, dealer, damage, props, card, null,
            ModifyDamageHookType.All, CardPreviewMode.Normal, out _)));
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        // Before the Attacks leave the hand
        var block = DynamicVars.CalculatedBlock;
        var amount = block.Calculate(null);
        foreach (var attack in AttacksInHand(Owner)) await CardCmd.Exhaust(choiceContext, attack);
        await CreatureCmd.GainBlock(Owner.Creature, amount, block.Props, cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationExtra.UpgradeValueBy(1m);
}
