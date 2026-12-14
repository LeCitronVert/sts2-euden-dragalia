using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;

namespace EudenThePrince.EudenThePrinceCode.Equipment;

/// <summary>Calls <see cref="EquipmentCard.OnCombatStart"/> for every player's Equipment.</summary>
public class EquipmentStart() : CustomSingletonModel(HookType.Combat)
{
    public override async Task BeforeCombatStart()
    {
        if (CombatManager.Instance.DebugOnlyGetState() is not { } combat) return;
        foreach (var card in combat.Players.SelectMany(EquipmentPile.EquipmentOf).ToList()) await card.OnCombatStart();
    }
}
