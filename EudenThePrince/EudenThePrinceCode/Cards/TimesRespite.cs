using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>The player with the smallest part of their HP left, its owner included.</summary>
public class TimesRespite() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.AllAllies)
{
    protected override bool HasEnergyCostX => true;

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        var hp = ResolveEnergyXValue() + (IsUpgraded ? 1 : 0);
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        var ally = combat.PlayerCreatures.Where(player => player.IsAlive).MinBy(player => player.CurrentHp / (decimal)player.MaxHp);
        if (hp > 0 && ally != null) await CreatureCmd.Heal(ally, hp);
    }

    protected override void OnUpgrade()
    {
        // One more HP
    }
}
