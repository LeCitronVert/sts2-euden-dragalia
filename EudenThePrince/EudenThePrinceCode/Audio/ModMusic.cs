using BaseLib.Audio;
using BaseLib.Extensions;
using Godot;

namespace EudenThePrince.EudenThePrinceCode.Audio;

/// <summary>
/// Plays the mod's music, one track at a time, at the game's music volume. Local audio only.
/// The files loop on their own (tools/build_music.py and their .import settings).
/// </summary>
public static class ModMusic
{
    public static readonly string CharacterSelect = TrackPath("character_select");
    public static readonly string BossVictory = TrackPath("boss_victory");
    public static readonly string GameOver = TrackPath("game_over");
    public static readonly string Shapeshifting = TrackPath("shapeshifting");

    private const float FadeSeconds = 1.5f;

    private static AudioStreamPlayer? _player;
    private static string? _track;

    /// <summary>Not Path.Join: on Windows, its backslashes would never match a ResourcePath.</summary>
    private static string TrackPath(string name) => $"{MainFile.ResPath}/audio/{name}.ogg";

    /// <summary>BaseLib shares its players between mods: the stream tells whether this one still plays our track.</summary>
    public static bool IsPlaying(string track) =>
        _track == track && _player != null && GodotObject.IsInstanceValid(_player) && _player.Playing
        && _player.Stream?.ResourcePath == track;

    /// <summary>Starts a track (nothing happens if it's already playing). False if it can't play, e.g. the game is muted.</summary>
    public static bool Play(string track)
    {
        if (IsPlaying(track)) return true;
        Stop(fade: false);
        _player = ModAudio.PlaySoundGlobal(new ModSound(track, ModAudio.SoundType.Music));
        _track = _player != null ? track : null;
        return _player != null;
    }

    public static void Stop(bool fade = true)
    {
        if (_track != null && IsPlaying(_track))
        {
            if (fade)
            {
                _player!.FadeOut(FadeSeconds);
            }
            else
            {
                _player!.Stop();
                _player.GetParent()?.RemoveChild(_player);
            }
        }
        _player = null;
        _track = null;
    }
}
