using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>The player with the smallest part of their HP left, its owner included.</summary>
public class TimesRespite() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.AllAllies)
{
    protected override bool HasEnergyCostX => true;

    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    /// <summary>For each energy spent.</summary>
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<LifeShieldPower>(5m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<LifeShieldPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        var shield = (ResolveEnergyXValue() + (IsUpgraded ? 1 : 0)) * DynamicVars[nameof(LifeShieldPower)].BaseValue;
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        var ally = combat.PlayerCreatures.Where(player => player.IsAlive).MinBy(player => player.CurrentHp / (decimal)player.MaxHp);
        if (shield > 0m && ally != null) await PowerCmd.Apply<LifeShieldPower>(choiceContext, ally, shield, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        // One more energy's worth
    }
}
