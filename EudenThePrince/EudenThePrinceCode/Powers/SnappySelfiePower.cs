using BaseLib.Abstracts;
using EudenThePrince.EudenThePrinceCode.Cards;
using MegaCrit.Sts2.Core.Models.Powers;

namespace EudenThePrince.EudenThePrinceCode.Powers;

/// <summary>The Strength lost to <see cref="SnappySelfie"/>, until the end of its owner's turn. Named after the card.</summary>
public class SnappySelfiePower : CustomTemporaryPowerModelWrapper<SnappySelfie, StrengthPower>
{
    protected override bool InvertInternalPowerAmount => true;
}
