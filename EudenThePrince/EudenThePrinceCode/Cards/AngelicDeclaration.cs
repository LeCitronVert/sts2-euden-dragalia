using BaseLib.Utils;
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
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Ramiel's Dragon Ultimate. What powered it up stays for the next ones.</summary>
[Pool(typeof(TokenCardPool))]
public class AngelicDeclaration() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    private const string FumesVar = "CalculatedFumes";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonUltimate, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(3m),
        new CalculationExtraVar(1m),
        new CalculatedVar(FumesVar).WithMultiplier(static (card, _) => card.Owner.Creature.GetPowerAmount<AngelicDeclarationPower>()),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<NoxiousFumesPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var fumes = ((CalculatedVar)DynamicVars[FumesVar]).Calculate(null);
        await AttackAnimations.PlaySkill(Owner.Creature, "ultimate", 0.98f);
        await PowerCmd.Apply<NoxiousFumesPower>(choiceContext, Owner.Creature, fumes, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(2m);
}
