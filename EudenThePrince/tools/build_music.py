"""Converts the soundtrack (mp3 with a fade-out) into seamlessly looping .ogg files.

Each track repeats itself exactly: it's cut one loop length after its loop start, and Godot jumps back there (loop_offset in
the .import file). Loudness is brought to -18 LUFS, about the game's own music, as far as the peaks allow.

Usage: python3 tools/build_music.py [path to the ost folder, default ~/Downloads/euden/ost]
"""
import re
import subprocess
import sys
from pathlib import Path

OUT = Path(__file__).resolve().parent.parent / "EudenThePrince" / "audio"
RATE = 44100
TARGET_LUFS = -18.0
MAX_PEAK_DB = -1.0

# Source file: (name in the mod, loop start in seconds, loop length in samples, measured by matching the repeat)
TRACKS = {
    "bossvictory.mp3": ("boss_victory", 20, 1059690),
    "character_select.mp3": ("character_select", 20, 1227239),
    "gameover.mp3": ("game_over", 40, 2988351),
    "shapeshifting.mp3": ("shapeshifting", 20, 1303191),
}


def gain(source):
    log = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", source, "-af", "ebur128=peak=true", "-f", "null", "-"],
                         capture_output=True, text=True).stderr
    summary = log[log.rindex("Summary:"):]
    loudness = float(re.search(r"I:\s+(-?[\d.]+) LUFS", summary)[1])
    peak = float(re.search(r"Peak:\s+(-?[\d.]+) dBFS", summary)[1])
    return min(TARGET_LUFS - loudness, MAX_PEAK_DB - peak)


def main():
    ost = Path(sys.argv[1] if len(sys.argv) > 1 else "~/Downloads/euden/ost").expanduser()
    OUT.mkdir(parents=True, exist_ok=True)
    for file, (name, start, loop) in TRACKS.items():
        db = gain(ost / file)
        end = start * RATE + loop
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", ost / file, "-map", "0:a", "-map_metadata", "-1",
                        "-af", f"atrim=end_sample={end},volume={db:.2f}dB", "-c:a", "libvorbis", "-q:a", "6",
                        OUT / f"{name}.ogg"], check=True)
        print(f"{name}: {end / RATE:.3f}s, loops back to {start}s, {db:+.1f} dB")


if __name__ == "__main__":
    main()
