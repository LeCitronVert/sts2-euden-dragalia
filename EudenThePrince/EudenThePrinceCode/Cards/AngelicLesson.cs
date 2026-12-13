using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Ramiel's Dragon Ability.</summary>
[Pool(typeof(TokenCardPool))]
public class AngelicLesson() : EudenThePrinceCard(0, CardType.Skill, CardRarity.Token, TargetType.Self), IDragonAbility
{
    protected override bool HasEnergyCostX => true;

    private const string GaugeVar = "Gauge";

    public int GaugeCost => DynamicVars[GaugeVar].IntValue;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonAbility, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(GaugeVar, 20m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<AngelicDeclaration>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var powerUp = ResolveEnergyXValue();
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        if (powerUp > 0) await PowerCmd.Apply<AngelicDeclarationPower>(choiceContext, Owner.Creature, powerUp, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars[GaugeVar].UpgradeValueBy(-10m);
}
