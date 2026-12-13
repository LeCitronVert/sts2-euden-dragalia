using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Extensions;

/// <summary>Counts the debuffs of a creature.</summary>
public static class Debuffs
{
    private static IEnumerable<PowerModel> Of(Creature creature) =>
        creature.Powers.Where(power => power.TypeForCurrentAmount == PowerType.Debuff);

    /// <summary>How many different ones it has.</summary>
    public static int Unique(Creature creature) => Unique([creature]);

    /// <summary>How many different ones they have together.</summary>
    public static int Unique(IEnumerable<Creature> creatures) => creatures.SelectMany(Of).Select(power => power.Id).Distinct().Count();

    /// <summary>All their amounts together. The ones without a number count for 1, and lost Strength for what's lost.</summary>
    public static int Stacks(Creature creature) => Of(creature).Sum(power => Math.Max(1, Math.Abs(power.Amount)));

    /// <summary>The ones that can be reduced: not those without a number.</summary>
    public static List<PowerModel> Reducible(Creature creature) =>
        Of(creature).Where(power => power.StackType == PowerStackType.Counter).ToList();

    public static async Task Reduce(PlayerChoiceContext choiceContext, PowerModel debuff, decimal reduction, CardModel card)
    {
        reduction = Math.Min(reduction, Math.Abs(debuff.Amount));
        // Some are negative, like lost Strength
        await PowerCmd.ModifyAmount(choiceContext, debuff, debuff.Amount > 0 ? -reduction : reduction, null, card);
    }

    /// <summary>
    /// Whether a change to a power is a debuff applied to an enemy. What a temporary power does by itself isn't: that power
    /// already counted.
    /// </summary>
    public static bool IsAppliedToEnemy(PowerModel power, decimal change) =>
        change != 0m && power.Owner.IsEnemy && power.GetTypeForAmount(change) == PowerType.Debuff && power is not ITemporaryPower;
}
