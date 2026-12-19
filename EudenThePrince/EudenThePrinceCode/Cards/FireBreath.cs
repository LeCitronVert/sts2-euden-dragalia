using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Brunhilda's Dragon Ability. Retained, like Midgardsormr's.</summary>
[Pool(typeof(TokenCardPool))]
public class FireBreath() : EudenThePrinceCard(1, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy), IDragonAbility
{
    private const string GaugeVar = "Gauge";
    /// <summary>When the flames reach the enemy (see scenes/vfx/fire_breath.gd).</summary>
    private const float HitDelay = 1.15f;

    public int GaugeCost => DynamicVars[GaugeVar].IntValue;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonAbility, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6m, ValueProp.Move), new PowerVar<BurnPower>(1m), new DynamicVar(GaugeVar, 15m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BurnPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithAttackerAnim("fire_breath", HitDelay)
            .WithAttackerFx(() => FireVfx.Breath(Owner.Creature, cardPlay.Target))
            .WithHitVfxNode(FireVfx.Impact)
            .Execute(choiceContext);
        if (cardPlay.Target.IsAlive)
            await PowerCmd.Apply<BurnPower>(choiceContext, cardPlay.Target, DynamicVars[nameof(BurnPower)].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars[nameof(BurnPower)].UpgradeValueBy(1m);
    }
}
