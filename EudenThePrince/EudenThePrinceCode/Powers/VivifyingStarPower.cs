using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>The owner gets another player's Pacts, as long as that player has enough Dragon Energy (<see cref="Shapeshifting.ActivePacts"/>).</summary>
public class VivifyingStarPower : EudenThePrincePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    private const string GiverVar = "Giver";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new StringVar(GiverVar)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DragonKeywords.Pact)];

    /// <summary>Whose Pacts they are.</summary>
    public Player? Giver { get; private set; }

    public void SetGiver(Player giver)
    {
        Giver = giver;
        ((StringVar)DynamicVars[GiverVar]).StringValue = giver.Creature.Name;
    }
}
