using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Wyrmprints;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Life Shield the first time its owner drops below half their HP. Starting the combat there doesn't count.</summary>
public class GiveMeYourWounded() : WyrmprintCard(0, CardRarity.Uncommon)
{
    private bool _wasLow;
    private bool _isUsed;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<LifeShieldPower>(10m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<LifeShieldPower>()];

    private bool IsLow => Owner.Creature.CurrentHp * 2m < Owner.Creature.MaxHp;

    public override Task OnCombatStart()
    {
        _wasLow = IsLow;
        _isUsed = false;
        return Task.CompletedTask;
    }

    public override async Task OnHpChanged()
    {
        var dropped = IsLow && !_wasLow;
        _wasLow = IsLow;
        if (!dropped || _isUsed) return;
        _isUsed = true;
        await PowerCmd.Apply<LifeShieldPower>(new ThrowingPlayerChoiceContext(), Owner.Creature,
            DynamicVars[nameof(LifeShieldPower)].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars[nameof(LifeShieldPower)].UpgradeValueBy(4m);
}
