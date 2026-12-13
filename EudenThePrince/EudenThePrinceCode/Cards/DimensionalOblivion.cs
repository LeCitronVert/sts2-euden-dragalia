using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Chronos Nyx's Dragon Ultimate.</summary>
[Pool(typeof(TokenCardPool))]
public class DimensionalOblivion() : EudenThePrinceCard(0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    private const string HitsVar = "CalculatedHits";
    private const float HitDelay = 0.78f;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;
    public override int MaxUpgradeLevel => 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(30m, ValueProp.Move),
        new CalculationBaseVar(0m),
        new CalculationExtraVar(1m),
        new CalculatedVar(HitsVar).WithMultiplier(static (card, _) => ChronosNyx.Others(card.Owner).Count()),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        var dragons = ChronosNyx.Others(Owner).ToList();
        foreach (var dragon in dragons) await CardCmd.Exhaust(choiceContext, dragon);
        if (dragons.Count == 0) return;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(dragons.Count).FromCard(this, cardPlay)
            .TargetingAllOpponents(combat)
            .WithAttackerAnim("ultimate", HitDelay).OnlyPlayAnimOnce()
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
