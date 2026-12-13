using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Its owner may be the one chosen: their Pacts then count twice.</summary>
public class VivifyingStar() : EudenThePrinceCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(3m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DragonKeywords.Pact)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        var creature = Owner.Creature;
        await CreatureCmd.TriggerAnim(creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.Heal(creature, DynamicVars.Heal.BaseValue);

        var players = combat.PlayerCreatures.Where(player => player.IsAlive).ToList();
        if (!IsUpgraded) players = Owner.RunState.Rng.CombatTargets.NextItem(players) is { } chosen ? [chosen] : [];
        foreach (var player in players)
        {
            var power = await PowerCmd.Apply<VivifyingStarPower>(choiceContext, player, 1m, creature, this);
            power?.SetGiver(Owner);
        }
    }

    protected override void OnUpgrade()
    {
        // Every player instead of one
    }
}
