using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class KnightsSpirit() : EudenThePrinceCard(3, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<KnightsSpiritPower>(50m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<LifeShieldPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        var percent = DynamicVars[nameof(KnightsSpiritPower)].BaseValue;
        if (IsUpgraded) await PowerCmd.Apply<KnightsSpiritAllPower>(choiceContext, Owner.Creature, percent, Owner.Creature, this);
        else await PowerCmd.Apply<KnightsSpiritPower>(choiceContext, Owner.Creature, percent, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        // Its owner gets some too
    }
}
