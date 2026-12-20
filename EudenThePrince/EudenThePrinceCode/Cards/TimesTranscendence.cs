using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Chronos Nyx's Dragon Ability. The other Dragon's is free. The target is for the ones that need one.</summary>
[Pool(typeof(TokenCardPool))]
public class TimesTranscendence() : EudenThePrinceCard(1, CardType.Skill, CardRarity.Token, TargetType.AnyEnemy), IDragonAbility
{
    private const string GaugeVar = "Gauge";

    public int GaugeCost => DynamicVars[GaugeVar].IntValue;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DragonKeywords.DragonAbility, CardKeyword.Retain];
    public override bool CanBeGeneratedInCombat => false;
    public override int MaxUpgradeLevel => 0;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(GaugeVar, 25m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.ReplayStatic)];

    protected override bool IsPlayable => OtherAbilities.Any();

    /// <summary>The Dragons that have one: <see cref="Elysium"/> doesn't.</summary>
    private IEnumerable<DragonCard> OtherAbilities => ChronosNyx.Others(Owner).Where(dragon => dragon.Ability is IDragonAbility);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        var abilities = OtherAbilities.Select(dragon => dragon.CreateSkill(dragon.Ability!, combat)).ToList();
        if (abilities.Count == 0) return;
        var ability = abilities[0];
        if (abilities.Count > 1)
        {
            var prompt = new LocString("static_hover_tips", "EUDENTHEPRINCE-TIMES_TRANSCENDENCE.choose");
            var chosen = await CardSelectCmd.FromSimpleGrid(choiceContext, abilities, Owner, new CardSelectorPrefs(prompt, 1));
            ability = chosen.FirstOrDefault() ?? ability;
        }

        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        // A copy: it's gone once played, and only this card takes from the gauge
        var copy = ability.CreateDupe(Owner);
        copy.BaseReplayCount++;
        await CardCmd.AutoPlay(choiceContext, copy, copy.TargetType == TargetType.AnyEnemy ? cardPlay.Target : null);
    }
}
