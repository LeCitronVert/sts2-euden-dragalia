using EudenThePrince.EudenThePrinceCode.Dragons;
using EudenThePrince.EudenThePrinceCode.Powers;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Visuals;

/// <summary>
/// The effects the player's Pacts have right now, one under the other on the right of the <see cref="DragonGauge"/>. Empty
/// without enough Dragon Energy for them. The Dragons with the same effect share a row.
/// </summary>
public sealed class PactColumn
{
    private const string DamageIcon = "res://images/packed/intents/attack/intent_attack_2.png";
    private const string GoldIcon = "res://images/packed/common_ui/top_bar/top_bar_gold.png";
    private const string BlockIcon = "res://images/ui/combat/block.png";
    private const int RowGap = 2;

    public VBoxContainer Root { get; }

    private readonly PactRow[] _rows;

    public PactColumn()
    {
        Root = new VBoxContainer { Name = "Pacts", MouseFilter = Control.MouseFilterEnum.Ignore };
        Root.AddThemeConstantOverride("separation", RowGap);
        _rows =
        [
            new PactRow("DAMAGE", GD.Load<Texture2D>(DamageIcon), dragon => dragon.PactAttackDamage),
            new PactRow("BLOCK", GD.Load<Texture2D>(BlockIcon), dragon => dragon.PactAttackBlock,
                () => HoverTipFactory.Static(StaticHoverTip.Block)),
            new PactRow("GOLD", GD.Load<Texture2D>(GoldIcon), dragon => dragon.PactAttackGold),
            new PactRow("BLOCKED_DAMAGE", GD.Load<Texture2D>(DamageIcon), dragon => dragon.PactBlockedDamage,
                () => HoverTipFactory.Static(StaticHoverTip.Block)),
            OfPower<StrengthPower>("STRENGTH", dragon => dragon.PactStrength),
            OfPower<BurnPower>("BURN", dragon => dragon.PactAttackBurn),
            OfPower<ParalysisPower>("PARALYSIS", dragon => dragon.PactAttackParalysis),
            OfPower<PoisonPower>("POISON", dragon => dragon.PactAttackPoison),
            OfPower<PoisonPower>("TURN_POISON", dragon => dragon.PactTurnPoison),
            OfPower<LifeShieldPower>("LIFE_SHIELD", dragon => dragon.PactAttackLifeShield),
            OfPower<GaugeShredderPower>("TURN_GAUGE", dragon => dragon.PactTurnGauge),
            OfPower<UrielsPointsPower>("POINTS", dragon => dragon.PactPoints),
            OfPower<ChargesPower>("CHARGES", dragon => dragon.PactDebuffCharges),
        ];
        foreach (var row in _rows) Root.AddChild(row.Root);
    }

    private static PactRow OfPower<TPower>(string key, Func<DragonCard, decimal> pact) where TPower : PowerModel =>
        new(key, ModelDb.Power<TPower>().Icon, pact, () => HoverTipFactory.FromPower<TPower>());

    public void Update(Player player)
    {
        foreach (var row in _rows) row.Update(player);
    }

    public void HideHoverTips()
    {
        foreach (var row in _rows) row.HideHoverTips();
    }
}
