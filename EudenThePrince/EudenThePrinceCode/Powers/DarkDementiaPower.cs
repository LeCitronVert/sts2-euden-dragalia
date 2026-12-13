using EudenThePrince.EudenThePrinceCode.Overdrive;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// The owner's next Attack takes no HP, but has Force Strike. The HP it would have taken still drain the Overdrive Gauge
/// (<see cref="OverdriveGauges"/>). Each card played has its own, for the same Attack: their Force Strikes multiply.
/// </summary>
public class DarkDementiaPower : EudenThePrincePower, IForceStrike
{
    private const string ForceStrikeVar = "ForceStrike";

    /// <summary>The HP not taken from each enemy by the current hit. The game deals with all of them before the gauges do.</summary>
    private Dictionary<Creature, decimal> _prevented = [];

    private static bool _isIgnored;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(ForceStrikeVar, 1m)];

    public decimal ForceStrike => DynamicVars[ForceStrikeVar].BaseValue;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        // Its own, not the canonical power's
        _prevented = [];
    }

    public void SetForceStrike(decimal forceStrike) => DynamicVars[ForceStrikeVar].BaseValue = forceStrike;

#if STS2_BETA
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, DamagePreviewTiming timing)
#else
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource)
#endif
    {
        if (_isIgnored || dealer != Owner || target.Side == Owner.Side || cardSource is not { Type: CardType.Attack } || amount <= 0m) return amount;
#if STS2_BETA
        if (timing == DamagePreviewTiming.None)
#endif
            _prevented[target] = amount;
        return 0m;
    }

    /// <summary>Until it's disposed, no HP loss is prevented or remembered: to know what a hit would take without this power.</summary>
    public static IDisposable Ignore() => new IgnoreScope();

    private sealed class IgnoreScope : IDisposable
    {
        public IgnoreScope() => _isIgnored = true;
        public void Dispose() => _isIgnored = false;
    }

    /// <summary>The HP the attacker's last hit didn't take from this enemy because of this power. Only given once.</summary>
    public static decimal TakePrevented(Creature attacker, Creature target)
    {
        var prevented = 0m;
        foreach (var power in attacker.Powers.OfType<DarkDementiaPower>())
        {
            if (power._prevented.Remove(target, out var amount)) prevented += amount;
        }
        return prevented;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Type != CardType.Attack || cardPlay.Card.Owner.Creature != Owner) return;
        // Replays are part of the same Attack
        if (cardPlay.PlayIndex < cardPlay.PlayCount - 1) return;
        await PowerCmd.Remove(this);
    }
}
