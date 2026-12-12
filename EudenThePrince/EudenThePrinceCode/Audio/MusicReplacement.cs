using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace EudenThePrince.EudenThePrinceCode.Audio;

/// <summary>When the game's boss victory and game over music are replaced.</summary>
public static class MusicReplacement
{
    /// <summary>The local player plays Euden (not just someone in the party), or the current fight has an enemy from this mod.</summary>
    public static bool Applies(IRunState? run)
    {
        if (run == null) return false;
        if (LocalContext.GetMe(run)?.Character is Character.EudenThePrince) return true;
        return run.CurrentRoom is CombatRoom room && IsFromMod(room.Encounter);
    }

    private static bool IsFromMod(EncounterModel encounter) =>
        IsFromMod((object)encounter)
        || encounter.SpawnedEnemies.Any(IsFromMod)
        || (encounter.HaveMonstersBeenGenerated && encounter.MonstersWithSlots.Any(monster => IsFromMod(monster.Item1)));

    private static bool IsFromMod(object model) => model.GetType().Assembly == typeof(MainFile).Assembly;
}
