using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>
/// From Shion the Bruiser's event A Dragon's Shape. A Dragon nobody becomes: choosing her gives Life Shield instead
/// (<see cref="InsteadOfShapeshifting"/>), for the same Dragon Energy, and Exhausts her like the others.
/// </summary>
[Pool(typeof(EventCardPool))]
public class Andromeda() : DragonCard(CardRarity.Event)
{
    private const string PactVar = "PactVigor";

    /// <summary>When the effects of her Unblessed Bonds land, in seconds.</summary>
    private const float EffectDelay = 0.667f;

    public override decimal PactPowerVigor => DynamicVars[PactVar].BaseValue;
    public override bool IsShapeshift => false;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PactVar, 1m), new PowerVar<LifeShieldPower>(30m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<VigorPower>(), HoverTipFactory.FromPower<LifeShieldPower>()];

    public override CardModel? Ability => null;
    public override CardModel? Ultimate => null;

    public override string ModelPath => Path.Join(MainFile.ResPath, "scenes", "andromeda_model.tscn");
    public override string GaugePortraitPath => Path.Join(MainFile.ResPath, "images", "gauge", "andromeda.png");

    /// <summary>She appears behind her owner for her Dragon Ultimate, Unblessed Bonds.</summary>
    public override async Task InsteadOfShapeshifting(PlayerChoiceContext choiceContext)
    {
        var creature = Owner.Creature;
        DragonCameo.Play(creature, this, "ultimate");
        await CreatureCmd.TriggerAnim(creature, "Cast", Owner.Character.CastAnimDelay);
        await Cmd.CustomScaledWait(EffectDelay / 2f, EffectDelay);
        await PowerCmd.Apply<LifeShieldPower>(choiceContext, creature, DynamicVars[nameof(LifeShieldPower)].BaseValue, creature, this);
    }

    /// <summary>Her Pact stays the same.</summary>
    protected override void OnUpgrade() => DynamicVars[nameof(LifeShieldPower)].UpgradeValueBy(10m);
}
