using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Extensions;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Midgardsormr Zero's Dragon Ultimate: up to twice the damage with a full Shapeshift Gauge, and a hit for each different debuff the enemies have together.</summary>
[Pool(typeof(TokenCardPool))]
public class PrimalTempest() : EudenThePrinceCard(0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    private const float HitDelay = 0.53f;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(1m),
        new ExtraDamageVar(1m), // What a full gauge adds
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) => Shapeshifting.GaugeLeft(card.Owner)),
        new DynamicVar(CalculatedHitsVar.BaseName, 12m),
        new CalculationExtraVar(1m),
        new CalculatedHitsVar().WithMultiplier(static (card, _) => Debuffs.Unique(card.CombatState!.HittableEnemies)),
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        var hits = (int)((CalculatedVar)DynamicVars["CalculatedHits"]).Calculate(null);
        await DamageCmd.Attack(DynamicVars.CalculatedDamage).WithHitCount(hits).FromCard(this, cardPlay).TargetingAllOpponents(combat)
            .WithAttackerAnim("ultimate", HitDelay).OnlyPlayAnimOnce()
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars[CalculatedHitsVar.BaseName].UpgradeValueBy(3m);
}
