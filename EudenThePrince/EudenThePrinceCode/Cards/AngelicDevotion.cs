using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Gabriel's Dragon Ultimate: up to twice the damage with a full Shapeshift Gauge.</summary>
[Pool(typeof(TokenCardPool))]
public class AngelicDevotion() : EudenThePrinceCard(0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
{
    private const float HitDelay = 0.8f;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;
    public override int MaxUpgradeLevel => 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(20m),
        new ExtraDamageVar(20m), // What a full gauge adds
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) => Shapeshifting.GaugeLeft(card.Owner)),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<LifeShieldPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var attack = await DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithAttackerAnim("ultimate", HitDelay)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        var dealt = attack.Results.SelectMany(results => results).Sum(result => result.UnblockedDamage);
        if (dealt <= 0 || CombatState is not { } combat) return;
        await PowerCmd.Apply<LifeShieldPower>(choiceContext, combat.PlayerCreatures.Where(player => player.IsAlive).ToList(), dealt,
            Owner.Creature, this);
    }
}
