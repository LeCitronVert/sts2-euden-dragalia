using BaseLib.Abstracts;
using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Extensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>
/// <see cref="Andromeda"/>'s Pact: Vigor whenever her owner gains a buff or a debuff. While they play an Attack, it waits until
/// the end of it: the game's Vigor never works again when some is added during the attack it's used for.
/// </summary>
public class PactVigor() : CustomSingletonModel(HookType.Combat)
{
    /// <summary>How many Attacks the player is playing: one may play another.</summary>
    private static readonly SpireField<Player, int> Attacks = new(() => 0);
    private static readonly SpireField<Player, int> Waiting = new(() => 0);

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        // Vigor itself doesn't count: it would never end
        if (power is VigorPower || power.Owner is not { Player: { } player, IsAlive: true } || !IsGained(power, amount)) return;
        var vigor = (int)Shapeshifting.SumPacts(player, dragon => dragon.PactPowerVigor);
        if (vigor <= 0) return;
        Waiting.Set(player, Waiting.Get(player) + vigor);
        if (Attacks.Get(player) == 0) await Give(choiceContext, player);
    }

    private static bool IsGained(PowerModel power, decimal change) =>
        power.IsVisible && (Buffs.IsGained(power, change)
            || (change != 0m && power.GetTypeForAmount(change) == PowerType.Debuff && power is not ITemporaryPower));

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card.Type == CardType.Attack) Attacks.Set(cardPlay.Player, Attacks.Get(cardPlay.Player) + 1);
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Type != CardType.Attack) return;
        Attacks.Set(cardPlay.Player, Math.Max(Attacks.Get(cardPlay.Player) - 1, 0));
        if (Attacks.Get(cardPlay.Player) == 0) await Give(choiceContext, cardPlay.Player);
    }

    private static async Task Give(PlayerChoiceContext choiceContext, Player player)
    {
        var vigor = Waiting.Get(player);
        Waiting.Set(player, 0);
        if (vigor > 0 && player.Creature.IsAlive)
            await PowerCmd.Apply<VigorPower>(choiceContext, player.Creature, vigor, player.Creature, null);
    }

    /// <summary>An Attack that killed its owner never gets to its end: nothing is left over from it, or from an earlier fight.</summary>
    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        foreach (var player in combatState.Players)
        {
            Attacks.Set(player, 0);
            Waiting.Set(player, 0);
        }
        return Task.CompletedTask;
    }
}
