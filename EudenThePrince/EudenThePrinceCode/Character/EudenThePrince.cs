using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Extensions;
using EudenThePrince.EudenThePrinceCode.Relics;
using EudenThePrince.EudenThePrinceCode.Visuals;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace EudenThePrince.EudenThePrinceCode.Character;

public class EudenThePrince : PlaceholderCharacterModel
{
    public const string CharacterId = "EudenThePrince";

    public static readonly Color Color = new("f7b63e");

    public override Color NameColor => Color;
    public override CharacterGender Gender => CharacterGender.Masculine;
    public override int StartingHp => 70;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<StrikePrince>(),
        ModelDb.Card<StrikePrince>(),
        ModelDb.Card<StrikePrince>(),
        ModelDb.Card<StrikePrince>(),
        ModelDb.Card<DefendPrince>(),
        ModelDb.Card<DefendPrince>(),
        ModelDb.Card<DefendPrince>(),
        ModelDb.Card<DefendPrince>(),
        ModelDb.Card<BlazingCirclet>(),
        ModelDb.Card<ExaltedFire>(),
        ModelDb.Card<Midgardsormr>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<ShiningPact>()];

    public override CardPoolModel CardPool => ModelDb.CardPool<EudenThePrinceCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<EudenThePrinceRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<EudenThePrincePotionPool>();

    /// <summary>His live 3D model (scenes/prince_visuals.gd). Its animations are named after BaseLib's triggers.</summary>
    public override NCreatureVisuals CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromScene(Path.Join(MainFile.ResPath, "scenes", "prince_character.tscn"));

    /// <summary>The length of his Die animation.</summary>
    public override float DeathAnimTime => 2f;

    public override string CustomCharacterSelectBg => Path.Join(MainFile.ResPath, "scenes", "char_select_bg_euden.tscn");

    /// <summary>Starting or continuing a run plays the <see cref="AdventureTransition"/>, with "The adventure continues!".</summary>
    public override string CustomCharacterSelectTransitionPath => AdventureTransition.MaterialPath;
    public override string CharacterTransitionSfx => AdventureTransition.VoicePath;

    /// <summary>A golden pactstone. Its rays are turned by the game.</summary>
    public override string CustomEnergyCounterPath => Path.Join(MainFile.ResPath, "scenes", "prince_energy.tscn");
    public override Color EnergyLabelOutlineColor => new("4a2408");

    public override string CustomRestSiteAnimPath => Path.Join(MainFile.ResPath, "scenes", "prince_rest.tscn");

    /// <summary>He strolls back and forth (scenes/merchant_stroll.gd).</summary>
    public override string CustomMerchantAnimPath => Path.Join(MainFile.ResPath, "scenes", "prince_merchant.tscn");

    /// <summary>His hand in the multiplayer relic fights. It moves from a pose to another: see <see cref="HandAnimation"/>.</summary>
    public override string CustomArmPointingTexturePath => HandAnimation.PointPath;
    public override string CustomArmRockTexturePath => HandAnimation.RockPath;
    public override string CustomArmPaperTexturePath => HandAnimation.PaperPath;
    public override string CustomArmScissorsTexturePath => HandAnimation.ScissorsPath;

    /*  PlaceholderCharacterModel will utilize placeholder basegame assets for most of your character assets until you
        override all the other methods that define those assets.
        These are just some of the simplest assets, given some placeholders to differentiate your character with.
        You don't have to, but you're suggested to rename these images. */
    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }

    public override string CustomIconTexturePath => "character_icon_char_name.png".CharacterUiPath();
    public override string CustomIconOutlineTexturePath => "character_icon_euden_outline.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_euden.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_euden_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_char_name.png".CharacterUiPath();
}