using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Jupiter's Dragon Ability. The damage is exactly the enemy's Paralysis: nothing else changes it.</summary>
[Pool(typeof(TokenCardPool))]
public class ThunderBolt() : EudenThePrinceCard(2, CardType.Skill, CardRarity.Token, TargetType.AllEnemies), IDragonAbility
{
    private const string GaugeVar = "Gauge";

    public int GaugeCost => DynamicVars[GaugeVar].IntValue;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonAbility, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(GaugeVar, 20m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ParalysisPower>()];

    protected override bool ShouldGlowGoldInternal => Paralysed.Any();

    private IEnumerable<Creature> Paralysed => CombatState?.HittableEnemies.Where(enemy => enemy.HasPower<ParalysisPower>()) ?? [];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AttackAnimations.PlaySkill(Owner.Creature, "thunder_bolt", 0.85f);
        foreach (var enemy in Paralysed.ToList())
        {
            VfxCmd.PlayOnCreatureCenter(enemy, "vfx/vfx_attack_lightning");
            await CreatureCmd.Damage(choiceContext, enemy, enemy.GetPowerAmount<ParalysisPower>(),
                ValueProp.Unpowered | ValueProp.Move, this, cardPlay);
        }
    }

    protected override void OnUpgrade() => DynamicVars[GaugeVar].UpgradeValueBy(-5m);
}
