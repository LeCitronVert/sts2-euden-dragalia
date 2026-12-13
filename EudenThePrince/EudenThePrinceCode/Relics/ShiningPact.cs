using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Relics;

public class ShiningPact() : DragonEnergyRelic(1m)
{
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<BrilliantDragalia>();
}
