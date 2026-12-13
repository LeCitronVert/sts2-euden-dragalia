using BaseLib.Abstracts;
using EudenThePrince.EudenThePrinceCode.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Unlocks;

namespace EudenThePrince.EudenThePrinceCode.Character;

public class EudenThePrinceCardPool : CustomCardPoolModel
{
    public override string Title => EudenThePrince.CharacterId; //This is not a display name.

    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();


    /* These HSV values will determine the color of your card back.
    They are applied as a shader onto an already colored image,
    so it may take some experimentation to find a color you like.
    Generally they should be values between 0 and 1. */
    public override float H => 1f; //Hue; changes the color.
    public override float S => 1f; //Saturation
    public override float V => 1f; //Brightness

    //Alternatively, leave these values at 1 and provide a custom frame image.
    /*public override Texture2D CustomFrame(CustomCardModel card)
    {
        //This will attempt to load EudenThePrince/images/cards/frame.png
        return PreloadManager.Cache.GetTexture2D("cards/frame.png".ImagePath());
    }*/

    //Color of small card icons
    public override Color DeckEntryCardColor => new("ffffff");

    public override bool IsColorless => false;

    /// <summary>
    /// With fewer cards of a type or rarity than this, colorless ones are offered too: more than a shop or a reward needs, as
    /// neither shows the same card twice.
    /// </summary>
    private const int EnoughCards = 6;

    /// <summary>
    /// The game fails (a black screen in shops) when there's nothing it can offer, and it never offers Basic cards. Each
    /// type's and rarity's stand-ins go away once the Prince has enough of his own.
    /// </summary>
    protected override IEnumerable<CardModel> FilterThroughEpochs(UnlockState unlockState, IEnumerable<CardModel> cards)
    {
        var own = base.FilterThroughEpochs(unlockState, cards).ToList();
        var missing = new[] { CardType.Attack, CardType.Skill, CardType.Power }
            .Where(type => own.Count(card => card.Type == type && IsOffered(card)) < EnoughCards).ToList();
        // There are no Common colorless cards
        var missingRarities = new[] { CardRarity.Uncommon, CardRarity.Rare }
            .Where(rarity => own.Count(card => card.Rarity == rarity && IsOffered(card)) < EnoughCards).ToList();
        if (missing.Count == 0 && missingRarities.Count == 0) return own;

        var colorless = ModelDb.CardPool<ColorlessCardPool>().GetUnlockedCards(unlockState, CardMultiplayerConstraint.None);
        return own.Concat(colorless.Where(card =>
            (missing.Contains(card.Type) || missingRarities.Contains(card.Rarity)) && IsOffered(card)));
    }

    private static bool IsOffered(CardModel card) =>
        card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare
        // Not there in every run
        && card.MultiplayerConstraint == CardMultiplayerConstraint.None;
}
