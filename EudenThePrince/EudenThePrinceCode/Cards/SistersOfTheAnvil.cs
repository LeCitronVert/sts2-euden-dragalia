using EudenThePrince.EudenThePrinceCode.Wyrmprints;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>What it does is in <see cref="AnvilVigor"/>.</summary>
public class SistersOfTheAnvil() : WyrmprintCard(0, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VigorPower>(1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

    public decimal Vigor => DynamicVars[nameof(VigorPower)].BaseValue;

    protected override void OnUpgrade() => DynamicVars[nameof(VigorPower)].UpgradeValueBy(1m);
}
