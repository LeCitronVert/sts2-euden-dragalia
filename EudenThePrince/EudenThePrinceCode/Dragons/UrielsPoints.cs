using BaseLib.Abstracts;
using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;

namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>
/// What <see cref="Uriel"/> thinks of his player, kept between fights. His Pact judges each attack dealt or received, once and not
/// for each hit. His Sigil judges the deaths, the victories and the curses drawn.
/// </summary>
public class UrielsPoints() : CustomSingletonModel(HookType.Combat)
{
    private const int Max = 100;

    private static readonly SavedSpireField<Player, int> SavedPoints = new(() => 0, "UrielsPoints");

    public static int Of(Player player) => SavedPoints.Get(player);

    public static void Add(Player player, int points)
    {
        if (points == 0) return;
        SavedPoints.Set(player, Math.Clamp(Of(player) + points, -Max, Max));
        player.Creature.GetPower<UrielsPointsPower>()?.Show(Of(player));
    }

    public override async Task BeforeCombatStart()
    {
        if (CombatManager.Instance.DebugOnlyGetState() is not { } combat) return;
        foreach (var player in combat.Players.Where(player => DragonPile.DragonsOf(player).Any(dragon => dragon is Uriel)).ToList())
        {
            var power = await PowerCmd.Apply<UrielsPointsPower>(new ThrowingPlayerChoiceContext(), player.Creature, 1m, player.Creature, null);
            power?.Show(Of(player));
        }
    }

    // ── Pact ─────────────────────────────────────────────────────────────────

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker is not { CombatState: { } combat } attacker) return Task.CompletedTask;
        var results = command.Results.SelectMany(hits => hits).ToList();
        if (attacker.Player is { } player)
        {
            if (command.ModelSource is CardModel { Type: CardType.Attack })
                JudgeAttack(player, results.Where(result => result.Receiver.Side == CombatSide.Enemy).ToList());
        }
        else if (attacker.Side == CombatSide.Enemy)
        {
            foreach (var target in combat.Players) JudgeDefense(target, results.Where(result => result.Receiver == target.Creature).ToList());
        }
        return Task.CompletedTask;
    }

    /// <summary>Good for unblocked damage, bad when all of it was blocked and the Block held.</summary>
    private static void JudgeAttack(Player player, IReadOnlyList<DamageResult> results)
    {
        if (results.Any(result => result.UnblockedDamage > 0)) Reward(player);
        else if (results.Any(result => result.BlockedDamage > 0 && result.Receiver.Block > 0)) Punish(player);
    }

    /// <summary>Bad for unblocked damage, good when all of it was blocked.</summary>
    private static void JudgeDefense(Player player, IReadOnlyList<DamageResult> results)
    {
        if (results.Any(result => result.UnblockedDamage > 0)) Punish(player);
        else if (results.Any(result => result.BlockedDamage > 0)) Reward(player);
    }

    private static void Reward(Player player) => Add(player, (int)Shapeshifting.SumPacts(player, dragon => dragon.PactPoints));

    private static void Punish(Player player) =>
        Add(player, -(int)Shapeshifting.SumPacts(player, dragon => dragon is Uriel uriel ? uriel.PactLoss : 0m));

    // ── Sigil ────────────────────────────────────────────────────────────────

    private static int Sigil(Player player, Func<Uriel, decimal> points) =>
        (int)Shapeshifting.ActiveSigils(player).OfType<Uriel>().Sum(points);

    /// <summary>Any enemy, whoever or whatever killed it. Someone who was saved at 0 HP still reached it.</summary>
    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature,
#if STS2_BETA
        CardModel? source,
#endif
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (CombatManager.Instance.DebugOnlyGetState() is not { } combat) return Task.CompletedTask;
        foreach (var player in combat.Players)
        {
            if (creature.IsPlayer) Add(player, -Sigil(player, uriel => uriel.SigilDeathLoss));
            else if (creature.Side == CombatSide.Enemy && !wasRemovalPrevented) Add(player, Sigil(player, uriel => uriel.SigilPoints));
        }
        return Task.CompletedTask;
    }

    public override Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (card.Type == CardType.Curse) Add(card.Owner, -Sigil(card.Owner, uriel => uriel.SigilCurseLoss));
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        foreach (var player in room.CombatState.Players) Add(player, Sigil(player, uriel => uriel.SigilPoints));
        return Task.CompletedTask;
    }
}
