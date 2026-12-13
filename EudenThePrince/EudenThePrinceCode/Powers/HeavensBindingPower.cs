using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>Strength lost for a few turns. The amount is how many are left. Each card played has its own.</summary>
public class HeavensBindingPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    public const decimal StrengthLoss = 2m;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(StrengthLoss)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    public override Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource) =>
        PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), target, -StrengthLoss, applier, cardSource, silent: true);

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner)) return;
        if (Amount > 1)
        {
            await PowerCmd.Decrement(this);
            return;
        }
        var owner = Owner;
        Flash();
        await PowerCmd.Remove(this);
        await PowerCmd.Apply<StrengthPower>(choiceContext, owner, StrengthLoss, owner, null, silent: true);
    }
}
