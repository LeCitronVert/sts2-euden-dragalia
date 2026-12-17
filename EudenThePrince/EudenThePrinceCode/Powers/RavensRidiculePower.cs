using EudenThePrince.EudenThePrinceCode.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Its owner loses that many hits from its attacks with several, until the end of its turn. Their intent shows it (<see cref="Patches.IntendedHitsPatch"/>).</summary>
public class RavensRidiculePower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>What's left of an attack's hits.</summary>
    public static int HitsLeft(Creature creature, int hits) =>
        hits > 1 ? Math.Max(hits - creature.GetPowerAmount<RavensRidiculePower>(), 0) : hits;

    public override int ModifyAttackHitCount(AttackCommand attack, int hitCount) =>
        attack.Attacker == Owner ? HitsLeft(Owner, hitCount) : hitCount;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner)) await PowerCmd.Remove(this);
    }
}
