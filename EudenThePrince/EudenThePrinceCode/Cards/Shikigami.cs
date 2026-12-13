using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>
/// What <see cref="OnmyojiIncantation"/> summons. At the end of its owner's turn, it attacks the frontmost enemy for its current
/// HP, and they get as much Block as the HP that took. It takes the enemies' unblocked hits before its owner, like Osty.
/// </summary>
public class Shikigami() : CustomPetModel(true)
{
    /// <summary>When its attack lands in its animation, in seconds.</summary>
    private const float HitDelay = 0.5f;

    public override int MinInitialHp => 1;
    public override int MaxInitialHp => 1;

    public override NCreatureVisuals CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromScene(Path.Join(MainFile.ResPath, "scenes", "shikigami_character.tscn"));

    /// <summary>A player only has one: the next ones make it bigger.</summary>
    public static async Task Summon(Player player, int hp)
    {
        if (player.Creature.Pets.FirstOrDefault(pet => pet is { Monster: Shikigami, IsAlive: true }) is { } shikigami)
        {
            await CreatureCmd.GainMaxHp(shikigami, hp);
            return;
        }
        shikigami = await PlayerCmd.AddPet<Shikigami>(player);
        await CreatureCmd.SetMaxAndCurrentHp(shikigami, hp);
    }

    /// <summary>What's beyond its HP goes through to its owner. Another pet may already be in the way.</summary>
    public override Creature ModifyUnblockedDamageTarget(Creature target, decimal amount, ValueProp props, Creature? dealer) =>
        Creature.IsAlive && target == Creature.PetOwner?.Creature && props.IsPoweredAttack() ? Creature : target;

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (Creature is not { IsAlive: true, PetOwner.Creature: { IsAlive: true } owner, CombatState: { } combat }) return;
        if (!participants.Contains(owner) || combat.HittableEnemies.FirstOrDefault() is not { } enemy) return;
        await CreatureCmd.TriggerAnim(Creature, "Attack", HitDelay);
        var results = await CreatureCmd.Damage(choiceContext, enemy, Creature.CurrentHp, ValueProp.Move, Creature, null, null);
        var block = results.Sum(result => result.UnblockedDamage);
        if (block > 0) await CreatureCmd.GainBlock(owner, block, ValueProp.Unpowered, null);
    }
}
