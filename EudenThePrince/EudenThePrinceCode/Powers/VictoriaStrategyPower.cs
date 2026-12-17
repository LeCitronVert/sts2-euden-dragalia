using EudenThePrince.EudenThePrinceCode.Extensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>The owner's Attacks apply Poison, once for each enemy they hit, like a Pact. The amount is how many turns are left.</summary>
public class VictoriaStrategyPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<PoisonPower>()];

    /// <summary>What each Attack applies.</summary>
    public const decimal Poison = 1m;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<PoisonPower>(Poison)];

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Owner || command.ModelSource is not CardModel { Type: CardType.Attack } card) return;
        var enemies = command.EnemiesHit();
        if (enemies.Count > 0) await PowerCmd.Apply<PoisonPower>(choiceContext, enemies, Poison, Owner, card);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner)) await PowerCmd.Decrement(this);
    }
}
