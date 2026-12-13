using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class BraveBastion() : EudenThePrinceCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private const string TurnsVar = "Turns";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(3m, ValueProp.Move), new PowerVar<StrengthPower>(1m), new DynamicVar(TurnsVar, 3m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (CombatState is not { } combat) return;
        foreach (var player in combat.PlayerCreatures.Where(creature => creature.IsAlive).ToList())
        {
            var power = await PowerCmd.Apply<BraveBastionPower>(choiceContext, player, DynamicVars[TurnsVar].BaseValue, Owner.Creature, this);
            if (power is { Amount: > 0 }) await power.GiveStrength(choiceContext, DynamicVars[nameof(StrengthPower)].BaseValue);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars[TurnsVar].UpgradeValueBy(2m);
    }
}
