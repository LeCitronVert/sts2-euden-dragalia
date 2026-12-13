using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>The same effect for every player.</summary>
public class BonAppetit() : EudenThePrinceCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.AllAllies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    private const string PercentVar = "HealPercent";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<StrengthPower>(3m), new PowerVar<DexterityPower>(3m), new HealVar(3m), new DynamicVar(PercentVar, 10m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<DexterityPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        await AttackAnimations.PlaySkill(Owner.Creature, "bon_appetit", 0.3f);
        var effect = Owner.RunState.Rng.CombatCardGeneration.NextInt(3);
        foreach (var player in combat.PlayerCreatures.Where(player => player.IsAlive).ToList())
        {
            switch (effect)
            {
                case 0:
                    await Give<StrengthPower>(choiceContext, player);
                    break;
                case 1:
                    await Give<DexterityPower>(choiceContext, player);
                    break;
                default:
                    await CreatureCmd.Heal(player, Math.Floor(player.MaxHp * DynamicVars[PercentVar].BaseValue / 100m));
                    break;
            }
        }
    }

    private async Task Give<TPower>(PlayerChoiceContext choiceContext, Creature player) where TPower : PowerModel
    {
        await PowerCmd.Apply<TPower>(choiceContext, player, DynamicVars[typeof(TPower).Name].BaseValue, Owner.Creature, this);
        await CreatureCmd.Heal(player, DynamicVars.Heal.BaseValue);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
