using EudenThePrince.EudenThePrinceCode.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Equipment;

/// <summary>An Equipment that only gives its owner some of a power, at the start of combat. Its counterpart for the cards that
/// are played is <see cref="PrincePowerCard{TPower}"/>.</summary>
public abstract class PowerEquipmentCard<TPower>(int cost, CardRarity rarity, decimal amount, decimal upgrade) :
    EquipmentCard(cost, rarity) where TPower : PowerModel
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<TPower>(amount)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<TPower>()];

    public override async Task OnCombatStart() =>
        await PowerCmd.Apply<TPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, DynamicVars[typeof(TPower).Name].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars[typeof(TPower).Name].UpgradeValueBy(upgrade);
}
