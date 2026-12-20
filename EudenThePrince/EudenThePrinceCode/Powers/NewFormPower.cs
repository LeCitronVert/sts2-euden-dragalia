using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Visuals;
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
/// The owner gives up their Dragons and what comes with them (<see cref="Shapeshifting"/>), and enters <see cref="OverdrivePower"/> at
/// once, for free. After <see cref="PlayerBreakPower"/>, they charge their Dragon Energy much faster, and faster again after each
/// Break. Once it's full, it's used up for another Overdrive.
/// </summary>
public class NewFormPower : EudenThePrincePower
{
    private const string SpeedVar = "Speed";
    // In %
    private const decimal FirstSpeed = 300m;
    private const decimal SpeedPerBreak = 25m;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(SpeedVar, FirstSpeed)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<OverdrivePower>(), HoverTipFactory.FromPower<PlayerBreakPower>()];

    /// <summary>What every gain is multiplied by.</summary>
    public decimal ChargeSpeed => DynamicVars[SpeedVar].BaseValue / 100m;

    public void SpeedUp() => DynamicVars[SpeedVar].BaseValue += SpeedPerBreak;

    /// <summary>The first Overdrive is free: the Dragon Energy is kept for the next one.</summary>
    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        ShapeshiftVisuals.EnterNewForm(Owner);
        return CanEnterOverdrive ? EnterOverdrive(new ThrowingPlayerChoiceContext()) : Task.CompletedTask;
    }

    // Every way to fill the gauge comes from damage dealt or taken

    public override Task AfterDamageReceivedLate(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource) => TryEnterOverdrive(choiceContext);

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature,
#if STS2_BETA
        CardModel? source,
#endif
        bool wasRemovalPrevented, float deathAnimLength) => TryEnterOverdrive(choiceContext);

    private bool CanEnterOverdrive => Owner.IsAlive && !Owner.HasPower<OverdrivePower>() && !Owner.HasPower<PlayerBreakPower>();

    private async Task TryEnterOverdrive(PlayerChoiceContext choiceContext)
    {
        if (CanEnterOverdrive && Owner.Player is { } player && Shapeshifting.TryUseFullGauge(player)) await EnterOverdrive(choiceContext);
    }

    private async Task EnterOverdrive(PlayerChoiceContext choiceContext)
    {
        Flash();
        await PowerCmd.Apply<OverdrivePower>(choiceContext, Owner, Owner.MaxHp, Owner, null);
    }
}
