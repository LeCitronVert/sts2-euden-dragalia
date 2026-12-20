using BaseLib.Abstracts;
using BaseLib.Utils;
using EudenThePrince.EudenThePrinceCode.Audio;
using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Enums;
using EudenThePrince.EudenThePrinceCode.Wyrmprints;
using EudenThePrince.EudenThePrinceCode.Extensions;
using EudenThePrince.EudenThePrinceCode.Powers;
using EudenThePrince.EudenThePrinceCode.Relics;
using EudenThePrince.EudenThePrinceCode.Visuals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>
/// Dragon Energy and shapeshifting.
/// <list type="bullet">
/// <item>Dragon Energy goes from 0 to 100% (see <see cref="Capacity"/>) and is kept between fights. Relics fill it. None is
/// gained while Shapeshifted.</item>
/// <item>Shapeshifting takes 50% of it, Exhausts the Dragon, discards the hand and gives a full Shapeshift Gauge (the amount of
/// <see cref="ShapeshiftedPower"/>), along with the Dragon's two cards and <see cref="CancelShapeshift"/>. Until he reverts,
/// nothing else can be drawn or played.</item>
/// <item>HP loss (<see cref="Patches.ShapeshiftHpPatch"/>) and the Dragon's cards drain the gauge. At 0, the Prince reverts
/// and these cards leave combat. It also loses <see cref="EndTurnDrain"/>% at the end of each of his turns. If he reverts during his
/// turn, he draws <see cref="RevertDraw"/> cards.</item>
/// <item>The Dragons in the Dragon Pile have a Pact: an effect that works as long as he has enough energy to shapeshift. The one he
/// became keeps its own, whatever his energy. Angels also have a Sigil, for a whole gauge of it.</item>
/// <item>With <see cref="NewFormPower"/>, none of it works any more, and a full gauge starts his Overdrive instead.
/// During it, what he gains fills the Overdrive Gauge back up (<see cref="OverdrivePower"/>).</item>
/// <item>With a <see cref="RenegadeQueen"/>, the Dragon Energy starts an Overdrive too, when its owner wants, instead of
/// shapeshifting (<see cref="OverdriveToggle"/>). The Pacts still work.</item>
/// </list>
/// </summary>
public class Shapeshifting() : CustomSingletonModel(HookType.Combat)
{
    public const int EnergyCost = 50;

    /// <summary>What the Shapeshift Gauge loses at the end of the player's turn, in %.</summary>
    public const int EndTurnDrain = 20;

    private const int RevertDraw = 2;

    /// <summary>For the Sigils. Other players may have a smaller gauge (<see cref="Shareshift"/>).</summary>
    private const int SigilEnergy = 100;

    /// <summary>The Prince's own gauge.</summary>
    private const int OwnCapacity = 100;

    /// <summary>The energy is saved in hundredths of a %.</summary>
    private const int Unit = 100;

    /// <summary>How long the Prince's Transform plays before the dragon takes his place.</summary>
    private const float TransformDelay = 0.8f;

    private static readonly SavedSpireField<Player, int> SavedEnergy = new(() => 0, "DragonEnergy");

    // ── Dragon Energy ────────────────────────────────────────────────────────

    /// <summary>How much Dragon Energy the player can store, in %: more than one gauge with <see cref="FathersLove"/>.</summary>
    public static int Capacity(Player player) => BaseCapacity(player) switch
    {
        0 => 0,
        var capacity => capacity + WyrmprintPile.WyrmprintsOf(player).OfType<FathersLove>().Sum(card => card.ExtraEnergy),
    };

    /// <summary>The size of the player's Shapeshift Gauge, in %: half of it for each <see cref="BrokenIdentity"/>.</summary>
    public static int GaugeCapacity(Player player) =>
        WyrmprintPile.WyrmprintsOf(player).OfType<BrokenIdentity>().Aggregate(BaseCapacity(player), (capacity, _) => Math.Max(capacity / 2, 1));

    /// <summary>
    /// The size of the player's gauge, in %, for both the Dragon Energy and the Shapeshift Gauge: the Prince's own, and what
    /// others share with him. Someone else only has the shared part. A <see cref="RenegadeQueen"/> adds its own to either.
    /// </summary>
    private static int BaseCapacity(Player player)
    {
        var shared = Shareshifting.SharedGauge(player);
        var isOwnGauge = player.Character is Character.EudenThePrince || player.Relics.Any(relic => relic is DragonEnergyRelic)
            // A Dragon that came from somewhere else, Exhausted while they are one
            || (shared == 0 && (DragonPile.DragonsOf(player).Count > 0 || player.Creature.HasPower<ShapeshiftedPower>()));
        return (isOwnGauge ? OwnCapacity : 0) + shared + RenegadeQueen.EquippedBy(player).Sum(card => card.Capacity);
    }

    /// <summary>The player's Dragon Energy, in %.</summary>
    public static decimal Energy(Player player) => Math.Min(SavedEnergy.Get(player) / (decimal)Unit, Capacity(player));

    /// <summary>The player's Dragon Energy, from 0 to 1 for a whole gauge. More than that doesn't count.</summary>
    public static decimal EnergyRatio(Player player) => Math.Min(Energy(player) / OwnCapacity, 1m);

    public static void GainEnergy(Player player, decimal percent)
    {
        var creature = player.Creature;
        if (creature.HasPower<ShapeshiftedPower>() || creature.HasPower<PlayerBreakPower>()) return;
        var capacity = Capacity(player);
        if (capacity == 0) return;
        percent *= DragonHastePower.Multiplier(creature);
        if (creature.GetPower<NewFormPower>() is { } newForm) percent *= newForm.ChargeSpeed;
        if (creature.GetPower<OverdrivePower>() is { } overdrive)
        {
            // Both are the same bar (DragonGauge)
            overdrive.Refill(percent / capacity);
            return;
        }
        SetEnergy(player, Energy(player) + percent);
        DragonPreloader.Update(player);
    }

    /// <summary>Takes all of a full gauge. Does nothing if it isn't.</summary>
    public static bool TryUseFullGauge(Player player)
    {
        if (Capacity(player) == 0 || Energy(player) < Capacity(player)) return false;
        SetEnergy(player, 0m);
        return true;
    }

    /// <summary>Takes everything the player has, and returns it.</summary>
    public static decimal UseAllEnergy(Player player)
    {
        var energy = Energy(player);
        SetEnergy(player, 0m);
        return energy;
    }

    private static void SetEnergy(Player player, decimal percent) =>
        SavedEnergy.Set(player, (int)(Math.Clamp(percent, 0m, Capacity(player)) * Unit));

    /// <summary>Each turn, for the energy kept from earlier fights. Combat is done loading by then.</summary>
    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        DragonPreloader.Update(player);
        return Task.CompletedTask;
    }

    // ── Shapeshifting ────────────────────────────────────────────────────────

    public static bool CanShapeshift(Player player) =>
        CombatManager.Instance.IsInProgress
        && player.Creature.IsAlive
        && player.PlayerCombatState?.Phase == PlayerTurnPhase.Play
        && !player.Creature.HasPower<ShapeshiftedPower>()
        && !player.Creature.HasPower<NewFormPower>()
        && !OverdriveToggle.IsUsedBy(player)
        && !IsLocked(player)
        && Energy(player) >= EnergyCost
        && DragonPile.DragonsOf(player).Count > 0;

    /// <summary>Shapeshifting is prevented for a while, whatever the Dragon Energy, and so are the Pacts. The Sigils still work.</summary>
    public static bool IsLocked(Player player) => player.Creature.HasPower<DaughterOfChaosPower>();

    /// <summary>The part of the player's Shapeshift Gauge left, from 0 to 1.</summary>
    public static decimal GaugeLeft(Player player) =>
        player.Creature.GetPowerAmount<ShapeshiftedPower>() / (decimal)Math.Max(GaugeCapacity(player), 1);

    /// <summary>The full halves of the player's Shapeshift Gauge left: 0, 1 or 2.</summary>
    public static int GaugeHalvesLeft(Player player) => (int)(GaugeLeft(player) * 2m);

    public static async Task Shapeshift(PlayerChoiceContext choiceContext, Player player, DragonCard dragon)
    {
        var creature = player.Creature;
        if (creature.CombatState is not { } combat) return;

        SetEnergy(player, Energy(player) - EnergyCost);
        if (!dragon.IsShapeshift)
        {
            await dragon.InsteadOfShapeshifting(choiceContext);
            await CardCmd.Exhaust(choiceContext, dragon);
            return;
        }
        ShapeshiftMusic.Start(player);
        ShapeshiftVisuals.Charge(creature);
        await CreatureCmd.TriggerAnim(creature, "shapeshift", TransformDelay);
        ShapeshiftVisuals.Show(creature, dragon);

        var power = await PowerCmd.Apply<ShapeshiftedPower>(choiceContext, creature, GaugeCapacity(player), creature, null);
        if (power == null)
        {
            // Combat just ended
            EndVisuals(player);
            return;
        }
        power.SetDragon(dragon);

        // With the power already there, so neither this nor the discarded cards can draw or play anything
        await CardCmd.Exhaust(choiceContext, dragon);
        if (PileType.Hand.GetPile(player).Cards.ToList() is { Count: > 0 } hand)
            await CardCmd.Discard(choiceContext, hand);
        // These may have hurt him enough to revert already
        if (!creature.HasPower<ShapeshiftedPower>()) return;
        await CardPileCmd.AddGeneratedCardsToCombat(dragon.CreateSkills(combat), PileType.Hand, player);
    }

    /// <summary>Back to normal, once the power is gone.</summary>
    public static async Task Revert(Player player)
    {
        EndVisuals(player);
        if (!CombatManager.Instance.IsInProgress || player.PlayerCombatState == null) return;
        var skills = player.PlayerCombatState.AllCards.Where(DragonKeywords.IsDragonSkill).ToList();
        if (skills.Count > 0) await CardPileCmd.RemoveFromCombat(skills);
    }

    /// <summary>A new hand to play with, if he still can this turn. After <see cref="Revert"/>.</summary>
    public static async Task DrawAfterRevert(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature.IsAlive && player.PlayerCombatState?.Phase == PlayerTurnPhase.Play)
            await CardPileCmd.Draw(choiceContext, RevertDraw, player);
    }

    private static void EndVisuals(Player player)
    {
        ShapeshiftVisuals.Revert(player.Creature);
        ShapeshiftMusic.Stop(player);
    }

    /// <summary>The powers are dropped without any notice when combat ends.</summary>
    public override Task AfterCombatEnd(CombatRoom room)
    {
        foreach (var player in room.CombatState.Players) EndVisuals(player);
        return Task.CompletedTask;
    }

    // ── Pacts ────────────────────────────────────────────────────────────────

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer?.Player is not { } player || !props.IsPoweredAttack()) return 0m;
        var bonus = SumPacts(player, dragon => dragon.PactStrength);
        if (cardSource is { Type: CardType.Attack }) bonus += SumPacts(player, dragon => dragon.PactAttackDamage);
        return bonus;
    }

    /// <summary>The Pacts that count as Dexterity: the same rules as the power.</summary>
    public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!props.IsPoweredCardOrMonsterMoveBlock()) return 0m;
        return (cardSource?.Owner ?? target.Player) is { } player ? SumPacts(player, dragon => dragon.PactStrength) : 0m;
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer?.Player is not { } player || target is not { Block: > 0 } || !props.IsPoweredAttack()) return 1m;
        return 1m + SumPacts(player, dragon => dragon.PactBlockedDamage) / 100m;
    }

    /// <summary>Block and Gold once per Attack, and debuffs once for each enemy it hit, however many times it hit them.</summary>
    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker?.Player is not { } player || command.ModelSource is not CardModel { Type: CardType.Attack } card) return;
        var block = SumPacts(player, dragon => dragon.PactAttackBlock);
        if (block > 0m) await CreatureCmd.GainBlock(player.Creature, block, ValueProp.Unpowered, null);

        var gold = SumPacts(player, dragon => dragon.PactAttackGold);
        if (gold > 0m) await PlayerCmd.GainGold(gold, player);

        var lifeShield = SumPacts(player, dragon => dragon.PactAttackLifeShield);
        if (lifeShield > 0m) await PowerCmd.Apply<LifeShieldPower>(choiceContext, player.Creature, lifeShield, player.Creature, card);

        var enemies = command.EnemiesHit();
        if (enemies.Count == 0) return;
        await Apply<BurnPower>(dragon => dragon.PactAttackBurn);
        await Apply<ParalysisPower>(dragon => dragon.PactAttackParalysis);
        await Apply<PoisonPower>(dragon => dragon.PactAttackPoison);

        async Task Apply<TPower>(Func<DragonCard, decimal> pact) where TPower : PowerModel
        {
            var amount = SumPacts(player, pact);
            if (amount > 0m) await PowerCmd.Apply<TPower>(choiceContext, enemies, amount, player.Creature, card);
        }
    }

    /// <summary>The Charges: the Pact's for the debuffs the player applies, and the Sigil's for the buffs they gain.</summary>
    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        // The Charges are a buff too
        if (power is not ChargesPower && power.Owner is { Player: { } owner, IsAlive: true } creature && Buffs.IsGained(power, amount))
        {
            var sigilCharges = ActiveSigils(owner).Sum(angel => angel.SigilBuffCharges);
            if (sigilCharges > 0m) await PowerCmd.Apply<ChargesPower>(choiceContext, creature, sigilCharges, creature, null);
        }

        if (applier is not { Player: { } player, IsAlive: true } || !Debuffs.IsAppliedToEnemy(power, amount)) return;
        var charges = SumPacts(player, dragon => dragon.PactDebuffCharges);
        if (charges > 0m) await PowerCmd.Apply<ChargesPower>(choiceContext, applier, charges, applier, null);
    }

    /// <summary>The Pacts and Sigils for the end of the turn, then what it takes from the Shapeshift Gauge.</summary>
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return;
        foreach (var creature in participants.ToList())
        {
            if (creature is not { Player: { } player, IsAlive: true, CombatState: { } combat }) continue;
            var poison = SumPacts(player, dragon => dragon.PactTurnPoison);
            if (poison > 0m) await PowerCmd.Apply<PoisonPower>(choiceContext, combat.HittableEnemies.ToList(), poison, creature, null);
            var gauge = SumPacts(player, dragon => dragon.PactTurnGauge);
            if (gauge > 0m)
            {
                await PowerCmd.Apply<GaugeShredderPower>(choiceContext, creature, gauge, creature, null);
                await PowerCmd.Apply<GaugePunisherPower>(choiceContext, creature, gauge, creature, null);
            }
            var lifeShield = ActiveSigils(player).Sum(angel => angel.SigilEnergyLifeShield) * (player.PlayerCombatState?.Energy ?? 0);
            if (lifeShield > 0m) await PowerCmd.Apply<LifeShieldPower>(choiceContext, creature, lifeShield, creature, null);
            var powerUp = ActiveSigils(player).Sum(angel => angel.SigilDeclaration);
            if (powerUp > 0m) await PowerCmd.Apply<AngelicDeclarationPower>(choiceContext, creature, powerUp, creature, null);
            if (creature.GetPower<ShapeshiftedPower>() is { } shapeshifted) await shapeshifted.Drain(choiceContext, EndTurnDrain);
        }
    }

    /// <summary>One of the Pacts' effects, for all the Dragons whose Pact works for the player.</summary>
    public static decimal SumPacts(Player player, Func<DragonCard, decimal> pact) => ActivePacts(player).Sum(pact);

    /// <summary>
    /// The Dragons whose Pact works for the player right now: their own, and the ones other players gave them
    /// (<see cref="VivifyingStarPower"/>). Each needs its owner to have enough Dragon Energy, or to have become that Dragon.
    /// </summary>
    public static IEnumerable<DragonCard> ActivePacts(Player player) =>
        player.Creature.GetPowerInstances<VivifyingStarPower>().Select(power => power.Giver).OfType<Player>().Prepend(player).SelectMany(OwnPacts);

    /// <summary>The player's own Dragons whose Pact works right now.</summary>
    public static IEnumerable<DragonCard> OwnPacts(Player player)
    {
        if (player.Creature.IsDead || player.Creature.HasPower<NewFormPower>() || IsLocked(player)) return [];
        List<DragonCard> dragons = Energy(player) >= EnergyCost ? [.. DragonPile.DragonsOf(player)] : [];
        if (player.Creature.GetPower<ShapeshiftedPower>()?.Dragon is { } current && !dragons.Contains(current)) dragons.Insert(0, current);
        return dragons.Any(dragon => dragon.DisablesOtherPacts) ? dragons.Where(dragon => dragon.DisablesOtherPacts) : dragons;
    }

    /// <summary>The player's Angels, if their Sigils work right now.</summary>
    public static IEnumerable<AngelCard> ActiveSigils(Player player) =>
        Energy(player) >= SigilEnergy && !player.Creature.HasPower<NewFormPower>() ? DragonPile.DragonsOf(player).OfType<AngelCard>() : [];

    // ── The Dragon's cards ───────────────────────────────────

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        !DragonKeywords.IsDragonSkill(card) || card.Owner.Creature.GetPowerAmount<ShapeshiftedPower>() > 0;

    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources,
        CardLocation cardLocation)
    {
        if (!card.Keywords.Contains(DragonKeywords.DragonAbility)) return cardLocation;
        // Copies that vanish and Exhausted cards still do
        if (cardLocation.pileType is PileType.None or PileType.Exhaust) return cardLocation;
        return cardLocation with { pileType = PileType.Hand, position = CardPilePosition.Top };
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var card = cardPlay.Card;
        // Replays are part of the same use
        if (cardPlay.PlayIndex < cardPlay.PlayCount - 1) return;
        if (card.Owner.Creature.GetPower<ShapeshiftedPower>() is not { } power) return;

        if (card.Keywords.Contains(DragonKeywords.DragonUltimate))
        {
            // The dragon finishes its move first: its damage lands well before the end of it
            var timeLeft = ShapeshiftVisuals.UltimateTimeLeft(card.Owner.Creature);
            await Cmd.CustomScaledWait(timeLeft, timeLeft);
        }
        var cost = GaugeCost(card, power);
        if (cost > 0) await power.Drain(choiceContext, cost);
    }

    /// <summary>Whether the player would go back to their normal form after playing this card now.</summary>
    public static bool WouldEnd(CardModel card) =>
        card.Owner.Creature.GetPower<ShapeshiftedPower>() is { } power && GaugeCost(card, power) >= power.Amount && card.CanPlay();

    /// <summary>The part of the Shapeshift Gauge the card takes, in %.</summary>
    private static int GaugeCost(CardModel card, ShapeshiftedPower power) =>
        // Another card played a copy of it
        card.IsDupe ? 0
        : card is CancelShapeshift || card.Keywords.Contains(DragonKeywords.DragonUltimate) ? power.Amount
        : card is IDragonAbility ability ? ability.GaugeCost
        : 0;
}
