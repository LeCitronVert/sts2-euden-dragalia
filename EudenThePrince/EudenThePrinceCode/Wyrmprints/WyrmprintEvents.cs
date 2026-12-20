using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Rooms;

namespace EudenThePrince.EudenThePrinceCode.Wyrmprints;

/// <summary>Tells the players' Wyrmprints what happens in combat (<see cref="WyrmprintCard"/>'s "On" methods).</summary>
public class WyrmprintEvents() : CustomSingletonModel(HookType.Combat)
{
    public override async Task BeforeCombatStart()
    {
        if (CombatManager.Instance.DebugOnlyGetState() is not { } combat) return;
        foreach (var card in combat.Players.SelectMany(WyrmprintPile.WyrmprintsOf).ToList()) await card.OnCombatStart();
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature.IsDead) return;
        foreach (var card in WyrmprintPile.WyrmprintsOf(player)) await card.OnTurnStart(choiceContext);
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature is not { Player: { } player, IsAlive: true }) return;
        foreach (var card in WyrmprintPile.WyrmprintsOf(player)) await card.OnHpChanged();
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        foreach (var card in room.CombatState.Players.SelectMany(WyrmprintPile.WyrmprintsOf).ToList()) await card.OnCombatEnd();
    }

    /// <summary>The player went back to their normal form.</summary>
    public static async Task Reverted(Player player)
    {
        if (!CombatManager.Instance.IsInProgress || player.Creature.IsDead) return;
        foreach (var card in WyrmprintPile.WyrmprintsOf(player)) await card.OnRevert();
    }

    /// <summary>An enemy entered Break, whoever did it. Only for the players who can still play this turn.</summary>
    public static async Task EnemyBroken(PlayerChoiceContext choiceContext, ICombatState combat)
    {
        foreach (var player in combat.Players.ToList())
        {
            if (player.Creature.IsDead || player.PlayerCombatState?.Phase != PlayerTurnPhase.Play) continue;
            foreach (var card in WyrmprintPile.WyrmprintsOf(player)) await card.OnEnemyBreak(choiceContext);
        }
    }
}
