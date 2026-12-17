using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Fills the Dragon Energy, then its copy in the deck isn't in the next fights (<see cref="SittingOut"/>).</summary>
public class BanishEvil() : EudenThePrinceCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private const string EnergyVar = "DragonEnergy";
    private const string FightsVar = "Fights";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(EnergyVar, 50m), new DynamicVar(FightsVar, 3m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        Shapeshifting.GainEnergy(Owner, DynamicVars[EnergyVar].BaseValue);
        // None for a copy made in combat
        if (DeckVersion is BanishEvil card) SittingOut.SetFights(card, DynamicVars[FightsVar].IntValue);
    }

    /// <summary>{Resting}: how many fights are left, in the deck.</summary>
    protected override void AddExtraArgsToDescription(LocString description)
    {
        var fights = IsMutable ? SittingOut.Fights(this) : 0;
        if (fights <= 0)
        {
            description.Add("Resting", "");
            return;
        }
        var resting = new LocString("cards", $"{Id.Entry}.resting");
        resting.Add("Left", fights);
        description.Add("Resting", "\n" + resting.GetFormattedText());
    }

    protected override void OnUpgrade() => DynamicVars[EnergyVar].UpgradeValueBy(50m);
}
