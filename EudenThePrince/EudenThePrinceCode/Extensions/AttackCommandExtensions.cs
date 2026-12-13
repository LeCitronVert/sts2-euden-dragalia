using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace EudenThePrince.EudenThePrinceCode.Extensions;

public static class AttackCommandExtensions
{
    /// <summary>The enemies still standing after the attack hit them, each of them once.</summary>
    public static IReadOnlyList<Creature> EnemiesHit(this AttackCommand command) =>
        command.Results.SelectMany(results => results).Select(result => result.Receiver)
            .Where(creature => creature.Side == CombatSide.Enemy && creature.IsAlive).Distinct().ToList();
}
