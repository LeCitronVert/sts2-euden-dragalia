using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Midgardsormr's Dragon Ability. Retained: it would otherwise be gone after the turn he's shapeshifted into.</summary>
[Pool(typeof(TokenCardPool))]
public class WindwyrmsClaw() : EudenThePrinceCard(1, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy), IDragonAbility
{
    private const string GaugeVar = "Gauge";

    public int GaugeCost => DynamicVars[GaugeVar].IntValue;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonAbility, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(9m, ValueProp.Move), new DynamicVar(GaugeVar, 10m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1m);
}
