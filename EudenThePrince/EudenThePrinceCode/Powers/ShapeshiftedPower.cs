using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>
/// The Prince is a dragon. The amount is the Shapeshift Gauge, in %: HP loss drains it
/// (<see cref="Patches.ShapeshiftHpPatch"/>), and the dragon's cards too (<see cref="Shapeshifting"/>). Only these cards can
/// be played, and none can be drawn: they're never in the Draw Pile.
/// </summary>
public class ShapeshiftedPower : EudenThePrincePower
{
    private const string DragonVar = "Dragon";

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new StringVar(DragonVar)];

    /// <summary>The one the owner became. It's Exhausted by then.</summary>
    public DragonCard? Dragon { get; private set; }

    public void SetDragon(DragonCard dragon)
    {
        Dragon = dragon;
        ((StringVar)DynamicVars[DragonVar]).StringValue = dragon.Title;
    }

    /// <summary>The turn's own draw too.</summary>
    public override bool ShouldDraw(Player player, bool fromHandDraw) => player != Owner.Player;

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        card.Owner != Owner.Player || DragonKeywords.IsDragonSkill(card);

    /// <summary>Takes part of the gauge, and reverts the Prince if it's empty.</summary>
    public async Task Drain(int gauge)
    {
        SetAmount(Math.Max(Amount - gauge, 0));
        if (Amount <= 0) await PowerCmd.Remove(this);
    }

    /// <summary>The gauge was already drained by the hit.</summary>
    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner && Amount <= 0) await PowerCmd.Remove(this);
    }

    public override Task AfterRemoved(Creature oldOwner) =>
        oldOwner.Player is { } player ? Shapeshifting.Revert(player) : Task.CompletedTask;
}
