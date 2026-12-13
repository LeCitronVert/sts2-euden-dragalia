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

/// <summary>Mercury's Dragon Ability. The Block counts the whole damage, blocked or beyond the enemy's HP, like the game's Fisticuffs.</summary>
[Pool(typeof(TokenCardPool))]
public class MotherlyScolding() : EudenThePrinceCard(3, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy), IDragonAbility
{
    private const string GaugeVar = "Gauge";

    public int GaugeCost => DynamicVars[GaugeVar].IntValue;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonAbility, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(15m, ValueProp.Move), new DynamicVar(GaugeVar, 20m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt", null, "blunt_attack.mp3")
            .Execute(choiceContext);
        var dealt = attack.Results.SelectMany(results => results).Sum(result => result.TotalDamage + result.OverkillDamage);
        if (dealt > 0) await PowerCmd.Apply<BlockNextTurnPower>(choiceContext, Owner.Creature, dealt, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5m);
}
