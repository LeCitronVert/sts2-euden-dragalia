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

/// <summary>Jupiter's Dragon Ultimate: one more hit for each half of the Shapeshift Gauge left.</summary>
[Pool(typeof(TokenCardPool))]
public class LightningRood() : EudenThePrinceCard(0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    private const string HitsVar = "CalculatedHits";
    /// <summary>When his wings hit the ground in the dragon's animation.</summary>
    private const float HitDelay = 0.4f;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10m, ValueProp.Move),
        new CalculationBaseVar(2m),
        new CalculationExtraVar(1m),
        new CalculatedVar(HitsVar).WithMultiplier(static (card, _) => Shapeshifting.GaugeHalvesLeft(card.Owner)),
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        var hits = (int)((CalculatedVar)DynamicVars[HitsVar]).Calculate(null);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, cardPlay).TargetingAllOpponents(combat)
            .WithAttackerAnim("ultimate", HitDelay).OnlyPlayAnimOnce()
            .WithHitFx("vfx/vfx_attack_lightning")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(1m);
}
