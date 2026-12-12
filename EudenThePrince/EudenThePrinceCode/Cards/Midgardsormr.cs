using EudenThePrince.EudenThePrinceCode.Dragons;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class Midgardsormr() : DragonCard(CardRarity.Basic)
{
    public override CardModel Ability => ModelDb.Card<WindwyrmsClaw>();
    public override CardModel Ultimate => ModelDb.Card<TornadoTail>();

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "midgardsormr_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "midgardsormr.png");
    public override string ElementIconPath => Path.Join(MainFile.ResPath, "images", "gauge", "wind.png");
}
