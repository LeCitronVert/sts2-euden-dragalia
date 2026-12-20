using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>
/// What a click on the Dragon Gauge does with a <see cref="RenegadeQueen"/>: all its Dragon Energy becomes an Overdrive Gauge
/// as full as it was. For a whole gauge of 100%, it's the player's max HP, like with <see cref="NewFormPower"/>.
/// </summary>
public static class OverdriveToggle
{
    /// <summary>Whether the player's gauge is an Overdrive Gauge they start by themselves.</summary>
    public static bool IsUsedBy(Player player) => RenegadeQueen.EquippedBy(player).Any();

    public static bool CanEnter(Player player) =>
        CombatManager.Instance.IsInProgress
        && player.Creature is { IsAlive: true } creature
        && player.PlayerCombatState?.Phase == PlayerTurnPhase.Play
        && IsUsedBy(player)
        && !creature.HasPower<OverdrivePower>() && !creature.HasPower<PlayerBreakPower>()
        && Shapeshifting.Energy(player) > 0m
        && Shapeshifting.Energy(player) * 2m >= Shapeshifting.Capacity(player);

    public static async Task Enter(PlayerChoiceContext choiceContext, Player player)
    {
        var creature = player.Creature;
        var capacity = Shapeshifting.Capacity(player);
        var filled = Shapeshifting.UseAllEnergy(player) / capacity;
        await CreatureCmd.TriggerAnim(creature, "Cast", player.Character.CastAnimDelay);
        var gauge = Math.Max(1, creature.MaxHp * capacity / 100);
        (await PowerCmd.Apply<OverdrivePower>(choiceContext, creature, gauge, creature, null))?.StartAt(filled);
    }
}

/// <summary>That click: goes through the game's action queue, so every player's game runs it.</summary>
public class OverdriveAction(Player player) : GameAction
{
    public override ulong OwnerId => player.NetId;
    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;

    protected override async Task ExecuteAction()
    {
        // It may have waited behind other actions (or been clicked twice)
        if (!OverdriveToggle.CanEnter(player))
        {
            Cancel();
            return;
        }
        await OverdriveToggle.Enter(new GameActionPlayerChoiceContext(this), player);
    }

    public override INetAction ToNetAction() => new NetOverdriveAction();

    public override string ToString() => $"{nameof(OverdriveAction)} for player {player.NetId}";
}

/// <summary><see cref="OverdriveAction"/> as sent to the other players. The sender is all there is to know.</summary>
public struct NetOverdriveAction : INetAction, IPacketSerializable
{
    public GameAction ToGameAction(Player player) => new OverdriveAction(player);

    public void Serialize(PacketWriter writer)
    {
    }

    public void Deserialize(PacketReader reader)
    {
    }
}
