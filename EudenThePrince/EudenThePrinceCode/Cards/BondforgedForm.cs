using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>With Midgardsormr Zero's Pact, all the other Dragons are given up for more Dragon Mastery.</summary>
public class BondforgedForm() : EudenThePrinceCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    /// <summary>In %, with Midgardsormr Zero.</summary>
    private const decimal FullMastery = 100m;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<DragonMasteryPower>(20m), new PowerVar<DragonHastePower>(50m), new EnergyVar(1), new CardsVar(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<DragonMasteryPower>(), HoverTipFactory.FromPower<DragonHastePower>(),
        HoverTipFactory.FromCard<MidgardsormrZero>(),
    ];

    protected override bool ShouldGlowGoldInternal => CombatState != null && HasZero;

    private bool HasZero => Shapeshifting.OwnPacts(Owner).Any(dragon => dragon is MidgardsormrZero);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var creature = Owner.Creature;
        await CreatureCmd.TriggerAnim(creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        ShapeshiftVisuals.Bondforge(creature);

        var mastery = DynamicVars[nameof(DragonMasteryPower)].BaseValue;
        if (HasZero)
        {
            foreach (var dragon in DragonPile.DragonsOf(Owner).Where(dragon => dragon is not MidgardsormrZero))
                await CardCmd.Exhaust(choiceContext, dragon);
            mastery = Math.Max(FullMastery - creature.GetPowerAmount<DragonMasteryPower>(), 0m);
        }
        if (mastery > 0m) await PowerCmd.Apply<DragonMasteryPower>(choiceContext, creature, mastery, creature, this);
        await PowerCmd.Apply<DragonHastePower>(choiceContext, creature, DynamicVars[nameof(DragonHastePower)].BaseValue,
            Owner.Creature, this);
        var power = await PowerCmd.Apply<BondforgedFormPower>(choiceContext, creature, DynamicVars.Cards.BaseValue, creature, this);
        power?.AddEnergy(DynamicVars.Energy.BaseValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[nameof(DragonMasteryPower)].UpgradeValueBy(30m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}
