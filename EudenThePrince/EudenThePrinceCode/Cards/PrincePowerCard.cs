using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>A Power card that only gives its owner some of a power.</summary>
public abstract class PrincePowerCard<TPower>(int cost, CardRarity rarity, decimal amount, decimal upgrade) :
    EudenThePrinceCard(cost, CardType.Power, rarity, TargetType.Self) where TPower : PowerModel
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<TPower>(amount)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<TPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await PowerCmd.Apply<TPower>(choiceContext, Owner.Creature, DynamicVars[typeof(TPower).Name].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars[typeof(TPower).Name].UpgradeValueBy(upgrade);
}
