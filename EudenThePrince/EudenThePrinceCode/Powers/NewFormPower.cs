using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// The owner gives up their Dragons and what comes with them (<see cref="Shapeshifting"/>). Once their Dragon Energy is full, it's
/// used up for <see cref="OverdrivePower"/>, until <see cref="PlayerBreakPower"/>. Then they charge again, faster after each Break.
/// </summary>
public class NewFormPower : EudenThePrincePower
{
    private const string SpeedVar = "Speed";
    /// <summary>In %.</summary>
    private const decimal SpeedPerBreak = 25m;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(SpeedVar, 0m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<OverdrivePower>(), HoverTipFactory.FromPower<PlayerBreakPower>()];

    /// <summary>What every gain is multiplied by.</summary>
    public decimal ChargeSpeed => 1m + DynamicVars[SpeedVar].BaseValue / 100m;

    public void SpeedUp() => DynamicVars[SpeedVar].BaseValue += SpeedPerBreak;

    // The gauge may already be full. Then, every way to fill it comes from damage dealt or taken
    public override Task AfterApplied(Creature? applier, CardModel? cardSource) => TryEnterOverdrive(new ThrowingPlayerChoiceContext());

    public override Task AfterDamageReceivedLate(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource) => TryEnterOverdrive(choiceContext);

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature,
#if STS2_BETA
        CardModel? source,
#endif
        bool wasRemovalPrevented, float deathAnimLength) => TryEnterOverdrive(choiceContext);

    private async Task TryEnterOverdrive(PlayerChoiceContext choiceContext)
    {
        if (Owner is not { Player: { } player, IsAlive: true } || Owner.HasPower<OverdrivePower>() || Owner.HasPower<PlayerBreakPower>()) return;
        if (!Shapeshifting.TryUseFullGauge(player)) return;
        Flash();
        await PowerCmd.Apply<OverdrivePower>(choiceContext, Owner, Owner.MaxHp, Owner, null);
    }
}
