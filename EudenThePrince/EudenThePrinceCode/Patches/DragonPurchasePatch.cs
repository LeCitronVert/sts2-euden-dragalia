using EudenThePrince.EudenThePrinceCode.Dragons;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;

namespace EudenThePrince.EudenThePrinceCode.Patches;

/// <summary>
/// Buying a Dragon the player already has: it merges into theirs instead of joining the deck (<see cref="DragonCard"/>), which the
/// merchant takes for a lack of space. The sale would be refused, with the level given for free.
/// </summary>
#if STS2_BETA
[HarmonyPatch(typeof(MerchantCardEntry), "OnTryPurchaseInternal")]
#else
[HarmonyPatch(typeof(MerchantCardEntry), "OnTryPurchase")]
#endif
public static class DragonPurchasePatch
{
    private static readonly AccessTools.FieldRef<MerchantEntry, Player> PlayerRef =
        AccessTools.FieldRefAccess<MerchantEntry, Player>("_player");

    [HarmonyPrefix]
    public static bool Prefix(MerchantCardEntry __instance, bool ignoreCost, ref Task<(bool, int)> __result)
    {
        var player = PlayerRef(__instance);
        if (__instance.CreationResult?.Card is not DragonCard dragon || DragonCard.OwnedCopy(player, dragon) == null) return true;
        __result = Purchase(__instance, player, dragon, ignoreCost);
        return false;
    }

    /// <summary>The game's own purchase, without its check.</summary>
    private static async Task<(bool, int)> Purchase(MerchantCardEntry entry, Player player, DragonCard dragon, bool ignoreCost)
    {
        await CardPileCmd.Add(dragon, PileType.Deck);
        var cost = entry.Cost;
        if (!ignoreCost) await PlayerCmd.LoseGold(cost, player, GoldLossType.Spent);
#if !STS2_BETA
        // The beta syncs the whole purchase
        RunManager.Instance.RewardSynchronizer.SyncLocalGoldLost(cost);
        RunManager.Instance.RewardSynchronizer.SyncLocalObtainedCard(dragon);
#endif
        return (true, ignoreCost ? 0 : cost);
    }
}
