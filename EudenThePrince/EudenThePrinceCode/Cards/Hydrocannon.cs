using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>
/// Mercury's Dragon Ultimate: +1% damage for each 1% left in the Shapeshift Gauge. The Block is the total dealt to all the
/// enemies, counted like <see cref="MotherlyScolding"/>'s.
/// </summary>
[Pool(typeof(TokenCardPool))]
public class Hydrocannon() : EudenThePrinceCard(0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    /// <summary>When the water comes out in the dragon's animation.</summary>
    private const float HitDelay = 0.55f;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(12m),
        new ExtraDamageVar(12m), // What a full gauge adds
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) => Shapeshifting.GaugeLeft(card.Owner)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        var attack = await DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, cardPlay).TargetingAllOpponents(combat)
            .WithAttackerAnim("ultimate", HitDelay)
            .WithHitFx("vfx/vfx_attack_blunt", null, "blunt_attack.mp3")
            .Execute(choiceContext);
        var dealt = attack.Results.SelectMany(results => results).Sum(result => result.TotalDamage + result.OverkillDamage);
        if (dealt > 0) await PowerCmd.Apply<BlockNextTurnPower>(choiceContext, Owner.Creature, dealt, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(3m);
        DynamicVars.ExtraDamage.UpgradeValueBy(3m);
    }
}
