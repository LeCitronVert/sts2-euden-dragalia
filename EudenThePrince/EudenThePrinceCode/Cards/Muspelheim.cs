using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>
/// Brunhilda's Dragon Ultimate: +1% damage for each 1% left in the Shapeshift Gauge. Retained, like Midgardsormr's.
/// </summary>
//todo : choose cost
[Pool(typeof(TokenCardPool))]
public class Muspelheim() : EudenThePrinceCard(0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    /// <summary>When she breathes fire from above in the dragon's animation.</summary>
    private const float HitDelay = 0.7f;

    protected override bool HasEnergyCostX => true;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(4m),
        new ExtraDamageVar(4m), // What a full gauge adds
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) =>
            card.Owner.Creature.GetPowerAmount<ShapeshiftedPower>() / (decimal)Math.Max(Shapeshifting.Capacity(card.Owner), 1)),
        new PowerVar<BurnPower>(1m),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BurnPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        var hits = 0;
        await DamageCmd.Attack(DynamicVars.CalculatedDamage).WithHitCount(ResolveEnergyXValue()).FromCard(this, cardPlay)
            .TargetingAllOpponents(combat)
            .WithAttackerAnim("ultimate", HitDelay).OnlyPlayAnimOnce()
            .WithHitFx("vfx/vfx_attack_slash")
            // Each hit's Burn is there for the next one
            .BeforeDamage(async () =>
            {
                if (hits++ > 0) await Burn(choiceContext, combat);
            })
            .Execute(choiceContext);
        if (hits > 0) await Burn(choiceContext, combat);
    }

    private Task Burn(PlayerChoiceContext choiceContext, ICombatState combat) =>
        PowerCmd.Apply<BurnPower>(choiceContext, combat.GetOpponentsOf(Owner.Creature).Where(enemy => enemy.IsAlive).ToList(),
            DynamicVars[nameof(BurnPower)].BaseValue, Owner.Creature, this);

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(2m);
        DynamicVars.ExtraDamage.UpgradeValueBy(2m);
        DynamicVars[nameof(BurnPower)].UpgradeValueBy(1m);
    }
}
