using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace EudenThePrince.EudenThePrinceCode.ExaltedGlories;

/// <summary><see cref="ExaltedGloryAction"/> as sent to the other players. The sender is all there is to know.</summary>
public struct NetExaltedGloryAction : INetAction, IPacketSerializable
{
    public GameAction ToGameAction(Player player) => new ExaltedGloryAction(player);

    public void Serialize(PacketWriter writer)
    {
    }

    public void Deserialize(PacketReader reader)
    {
    }
}
