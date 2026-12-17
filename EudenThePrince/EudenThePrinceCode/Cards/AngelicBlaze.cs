using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Uriel's Dragon Ultimate. Keeps his Points (<see cref="UrielsPoints"/>).</summary>
[Pool(typeof(TokenCardPool))]
public class AngelicBlaze() : EudenThePrinceCard(0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
{
    private const float HitDelay = 0.8f;
    private const int PointsPerDamage = 2;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;
    public override int MaxUpgradeLevel => 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(20m),
        new ExtraDamageVar(1m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) => Math.Max(UrielsPoints.Of(card.Owner), 0) / PointsPerDamage),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<UrielsPointsPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithAttackerAnim("ultimate", HitDelay)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
