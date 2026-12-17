using EudenThePrince.EudenThePrinceCode.Cards;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>The upgraded <see cref="KnightsSpirit"/>'s: its owner gets some too. Apart, so that each card played keeps its own effect.</summary>
public class KnightsSpiritAllPower : KnightsSpiritPower
{
    protected override bool IncludesOwner => true;

    // The same image
    public override string CustomPackedIconPath => ModelDb.Power<KnightsSpiritPower>().CustomPackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<KnightsSpiritPower>().CustomBigIconPath;
}
