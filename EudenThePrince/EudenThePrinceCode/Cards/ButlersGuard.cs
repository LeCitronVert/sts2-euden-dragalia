using EudenThePrince.EudenThePrinceCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Cards;

public class ButlersGuard() : EudenThePrinceCard(2, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string MissingHpVar = "MissingHp";

    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(10m, ValueProp.Move), new PowerVar<LifeShieldPower>(10m), new DynamicVar(MissingHpVar, 20m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<LifeShieldPower>()];

    protected override bool ShouldGlowGoldInternal => CombatState != null && IsHurt;

    private bool IsHurt => Owner.Creature.MaxHp - Owner.Creature.CurrentHp >= DynamicVars[MissingHpVar].BaseValue;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        if (IsHurt)
            await PowerCmd.Apply<LifeShieldPower>(choiceContext, Owner.Creature, DynamicVars[nameof(LifeShieldPower)].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
        DynamicVars[nameof(LifeShieldPower)].UpgradeValueBy(2m);
    }
}
