using BaseLib.Abstracts;
using EudenThePrince.EudenThePrinceCode.Extensions;
using Godot;

namespace EudenThePrince.EudenThePrinceCode.Character;

public class EudenThePrincePotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => EudenThePrince.Color;


    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
}