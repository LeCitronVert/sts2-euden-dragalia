using EudenThePrince.EudenThePrinceCode.Wyrmprints;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Block when its owner goes back to their normal form.</summary>
public class DragonAndTamer() : WyrmprintCard(0, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6m, ValueProp.Unpowered)];

    public override async Task OnRevert() =>
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}
