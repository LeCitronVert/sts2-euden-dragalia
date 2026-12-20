using EudenThePrince.EudenThePrinceCode.Cards;
using EudenThePrince.EudenThePrinceCode.Enums;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace EudenThePrince.EudenThePrinceCode.Dragons;

/// <summary>
/// A Dragon that also has a Sigil: an effect with a full gauge of Dragon Energy (<see cref="Shapeshifting.ActiveSigils"/>). Only one of
/// them per deck (<see cref="Patches.SecondAngelPatch"/>).
/// </summary>
public abstract class AngelCard(CardRarity rarity) : DragonCard(rarity)
{
    /// <summary>Its Sigil, if it's this one: the Gauge Shredder of its owner's Attacks, in %.</summary>
    public virtual decimal SigilGaugeShredder => 0m;

    /// <summary>Its Sigil, if it's this one: what it powers <see cref="AngelicDeclaration"/> up by at the end of the turn.</summary>
    public virtual decimal SigilDeclaration => 0m;

    /// <summary>Its Sigil, if it's this one: the Charges its owner gains whenever they gain a buff.</summary>
    public virtual decimal SigilBuffCharges => 0m;

    /// <summary>Its Sigil, if it's this one: the Life Shield its owner gains at the end of their turn for each energy left.</summary>
    public virtual decimal SigilEnergyLifeShield => 0m;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        [DragonKeywords.Dragon, DragonKeywords.Angel, DragonKeywords.Pact, DragonKeywords.Sigil];
}
