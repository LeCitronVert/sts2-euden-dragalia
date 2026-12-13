using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class DarkDementia() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    private const string ForceStrikeVar = "ForceStrike";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [PrinceKeywords.ForceStrike];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(ForceStrikeVar, 5m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AttackAnimations.PlaySkill(Owner.Creature, "offense_buff", 0.25f);
        var power = await PowerCmd.Apply<DarkDementiaPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        power?.SetForceStrike(DynamicVars[ForceStrikeVar].BaseValue);
    }

    protected override void OnUpgrade() => DynamicVars[ForceStrikeVar].UpgradeValueBy(2m);
}
