using BaseLib.Abstracts;
using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Wyrmprints;

/// <summary>
/// What <see cref="SistersOfTheAnvil"/> does: Vigor at the start of a turn, if its owner lost no HP during their previous one
/// (the enemies' turn doesn't count).
/// </summary>
public class AnvilVigor() : CustomSingletonModel(HookType.Combat)
{
    private static readonly SpireField<Player, bool> HurtThisTurn = new(() => false);
    private static readonly SpireField<Player, bool> HurtLastTurn = new(() => false);

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target.Player is { } player && result.UnblockedDamage > 0 && target.CombatState?.CurrentSide == CombatSide.Player)
            HurtThisTurn.Set(player, true);
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player) return Task.CompletedTask;
        foreach (var player in combatState.Players)
        {
            HurtLastTurn.Set(player, HurtThisTurn.Get(player));
            HurtThisTurn.Set(player, false);
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        // The first turn has no previous one
        if (player.PlayerCombatState is not { TurnNumber: > 1 } || HurtLastTurn.Get(player)) return;
        var vigor = WyrmprintPile.WyrmprintsOf(player).OfType<SistersOfTheAnvil>().Sum(card => card.Vigor);
        if (vigor > 0m) await PowerCmd.Apply<VigorPower>(choiceContext, player.Creature, vigor, player.Creature, null);
    }
}
