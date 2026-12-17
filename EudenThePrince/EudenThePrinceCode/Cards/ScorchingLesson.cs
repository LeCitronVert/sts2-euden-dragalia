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

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Uriel's Dragon Ability: spends his Points (<see cref="UrielsPoints"/>). Upgraded, some come back.</summary>
[Pool(typeof(TokenCardPool))]
public class ScorchingLesson() : EudenThePrinceCard(1, CardType.Skill, CardRarity.Token, TargetType.AllEnemies), IDragonAbility
{
    private const string MaxVar = "MaxPoints";
    private const string RefundVar = "PointsPerEnemy";
    private const string GaugeVar = "Gauge";

    public int GaugeCost => DynamicVars[GaugeVar].IntValue;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonAbility, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(GaugeVar, 40m), new DynamicVar(MaxVar, 30m), new DynamicVar(RefundVar, 0m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<UrielsPointsPower>(), HoverTipFactory.FromPower<BurnPower>()];

    protected override bool IsPlayable => UrielsPoints.Of(Owner) > 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        var spent = Math.Min(UrielsPoints.Of(Owner), DynamicVars[MaxVar].IntValue);
        if (spent <= 0) return;
        UrielsPoints.Add(Owner, -spent);
        var burnt = await PowerCmd.Apply<BurnPower>(choiceContext, combat.HittableEnemies.ToList(), spent, Owner.Creature, this);
        UrielsPoints.Add(Owner, burnt.Count * DynamicVars[RefundVar].IntValue);
    }

    protected override void OnUpgrade() => DynamicVars[RefundVar].UpgradeValueBy(2m);
}
