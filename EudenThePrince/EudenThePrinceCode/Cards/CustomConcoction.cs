using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Cards;

/// <summary>Each player gets their own draw of different effects.</summary>
public class CustomConcoction() : EudenThePrinceCard(1, CardType.Power, CardRarity.Rare, TargetType.AllAllies)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<StrengthPower>(2m),
        new PowerVar<DexterityPower>(2m),
        new PowerVar<VigorPower>(8m),
        new PowerVar<PlatingPower>(4m),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
        HoverTipFactory.FromPower<VigorPower>(),
        HoverTipFactory.FromPower<PlatingPower>(),
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combat) return;
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        var rng = Owner.RunState.Rng.CombatCardGeneration;
        foreach (var player in combat.PlayerCreatures.Where(player => player.IsAlive).ToList())
        {
            List<Func<Task>> effects = [Give<StrengthPower>, Give<DexterityPower>, Give<VigorPower>, Give<PlatingPower>];
            // Leaves 1 to 4 of them
            for (var removed = rng.NextInt(effects.Count); removed > 0; removed--) effects.RemoveAt(rng.NextInt(effects.Count));
            foreach (var effect in effects) await effect();

            Task Give<TPower>() where TPower : PowerModel =>
                PowerCmd.Apply<TPower>(choiceContext, player, DynamicVars[typeof(TPower).Name].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars[nameof(StrengthPower)].UpgradeValueBy(1m);
        DynamicVars[nameof(DexterityPower)].UpgradeValueBy(1m);
        DynamicVars[nameof(VigorPower)].UpgradeValueBy(2m);
        DynamicVars[nameof(PlatingPower)].UpgradeValueBy(2m);
    }
}
