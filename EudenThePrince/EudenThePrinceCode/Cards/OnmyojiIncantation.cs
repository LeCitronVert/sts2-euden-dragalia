using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class OnmyojiIncantation() : EudenThePrinceCard(3, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<BurnPower>(), HoverTipFactory.Static(StaticHoverTip.Block)];

    protected override bool ShouldGlowGoldInternal =>
        CombatState?.HittableEnemies.Any(enemy => enemy.HasPower<BurnPower>()) ?? false;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        await AttackAnimations.PlaySkill(Owner.Creature, "onmyoji_incantation", 1.5f);
        var burns = combat.HittableEnemies.Select(enemy => enemy.GetPower<BurnPower>()).OfType<BurnPower>().ToList();
        var hp = burns.Sum(burn => burn.Amount);
        foreach (var burn in burns) await PowerCmd.Remove(burn);
        if (hp > 0) await Shikigami.Summon(Owner, hp);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
