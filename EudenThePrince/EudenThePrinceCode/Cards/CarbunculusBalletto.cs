using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>This copy grows each time it's played, for the rest of the combat, like the game's Rampage.</summary>
public class CarbunculusBalletto() : EudenThePrinceCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const string ExtraDamageVar = "ExtraDamagePerPlay";
    private const string ExtraBurnVar = "ExtraBurnPerPlay";

    private decimal _damageFromPlays;
    private decimal _burnFromPlays;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(3m, ValueProp.Move), new PowerVar<BurnPower>(1m),
        new DynamicVar(ExtraDamageVar, 2m), new DynamicVar(ExtraBurnVar, 1m),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BurnPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        if (cardPlay.Target.IsAlive)
            await PowerCmd.Apply<BurnPower>(choiceContext, cardPlay.Target, DynamicVars[nameof(BurnPower)].BaseValue, Owner.Creature, this);

        _damageFromPlays += DynamicVars[ExtraDamageVar].BaseValue;
        _burnFromPlays += DynamicVars[ExtraBurnVar].BaseValue;
        DynamicVars.Damage.BaseValue += DynamicVars[ExtraDamageVar].BaseValue;
        DynamicVars[nameof(BurnPower)].BaseValue += DynamicVars[ExtraBurnVar].BaseValue;
    }

    protected override void AfterDowngraded()
    {
        base.AfterDowngraded();
        DynamicVars.Damage.BaseValue += _damageFromPlays;
        DynamicVars[nameof(BurnPower)].BaseValue += _burnFromPlays;
    }

    protected override void OnUpgrade()
    {
        DynamicVars[ExtraDamageVar].UpgradeValueBy(1m);
        DynamicVars[ExtraBurnVar].UpgradeValueBy(1m);
    }
}
