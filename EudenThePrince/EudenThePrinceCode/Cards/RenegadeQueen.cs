using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using EudenThePrince.EudenThePrinceCode.Wyrmprints;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>
/// From Shion the Bruiser's event A Dragon's Shape. Turns its owner's gauge into an Overdrive Gauge, and makes it longer: a
/// click on the Dragon Gauge enters Overdrive when it's at least half full (<see cref="OverdriveToggle"/>). During it, plays
/// <see cref="RenegadeDragonfall"/> at the start of each turn.
/// </summary>
[Pool(typeof(EventCardPool))]
public class RenegadeQueen() : WyrmprintCard(0, CardRarity.Event)
{
    private const string CapacityVar = "Capacity";

    /// <summary>What it adds to its owner's gauge, in % (<see cref="Shapeshifting.Capacity"/>).</summary>
    public int Capacity => DynamicVars[CapacityVar].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(CapacityVar, 50m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromCard<RenegadeDragonfall>(IsUpgraded),
        HoverTipFactory.FromPower<OverdrivePower>(),
        HoverTipFactory.FromPower<PlayerBreakPower>(),
    ];

    /// <summary>The player's, during combat.</summary>
    public static IEnumerable<RenegadeQueen> EquippedBy(Player player) => WyrmprintPile.WyrmprintsOf(player).OfType<RenegadeQueen>();

    public override Task OnCombatStart()
    {
        // Renegade Dragonfall's effects come with the Prince's model
        if (Owner.Character is not Character.EudenThePrince) DragonPreloader.Preload(ModelEffects.PrinceModelPath);
        return Task.CompletedTask;
    }

    public override async Task OnTurnStart(PlayerChoiceContext choiceContext)
    {
        if (!Owner.Creature.HasPower<OverdrivePower>() || CombatState is not { } combat) return;
        var card = combat.CreateCard<RenegadeDragonfall>(Owner);
        if (IsUpgraded)
        {
            card.UpgradeInternal();
            card.FinalizeUpgradeInternal();
        }
        // A copy: it's gone once played
        await CardCmd.AutoPlay(choiceContext, card.CreateDupe(Owner), null);
    }

    protected override void OnUpgrade() => DynamicVars[CapacityVar].UpgradeValueBy(50m);
}
