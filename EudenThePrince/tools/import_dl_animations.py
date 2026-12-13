"""Converts Dragalia Lost animations from a dl-model checkout into a Godot AnimationLibrary.

dl-model stores its clips as three.js JSON, which Godot can't import. Both use the same axes and bone names, so the
keys carry over as they are. The models must be imported with a root scale of 100 (see models/**/*.fbx.import):
the FBX files are in centimetres, the clips aren't.

Animations are picked by the name the dl-model viewer shows ("Take Damage"), or by code ("CMN_KNB_01"). Viewer codes can
chain clips ("A>B&ts=0.5"): ts (speed) and dur (part of the clip, in %) are applied, @ face changes are ignored.

Usage: python3 tools/import_dl_animations.py [path to dl-model, default ~/dl-model]
"""
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "EudenThePrince" / "animations"

# Viewer lists searched for names, in order.
NAME_LISTS = ("ani-quest.json", "ani-home.json", "ani-genericSkill.json", "ani-uniqueSkill.json")

# File: {name in the mod: (viewer name(s) or code(s), played one after the other, loops)}.
# idle, hit, attack, cast, powerup and die are the names BaseLib plays on its own (the game's triggers, in lower case).
LIBRARIES = {
    "prince_animations": {
        "idle": (["Idle"], True),
        "hit": (["Take Damage"], False),
        "hit_heavy": (["Knocked Away", "CMN_BST_06"], False),  # Knocked Away already ends on Stand Back Up's first clip
        "cast": (["Defense Buff"], False),
        "powerup": (["Support Skill"], False),
        "shapeshift": (["Transform"], False),
        "die": (["Die"], False),
        "merchant": (["Bob"], True),
        "rest": (["CMN_MWM_06"], True),  # The male Sit (there's a female one with the same name)
        "run": (["Fast Weapon Run"], True),  # For the start-of-run transition
        # See AttackAnimations.cs for when each one is used
        "attack": (["Diagonal Slash"], False),
        "attack_heavy": (["Front Flip Attack"], False),
        "attack_double": (["2 Slashes Backflip"], False),
        "attack_multi": (["3 Spins"], False),
        # Attacks with an animation of the same name in the viewer always use it
        "exalted_fire": (["Exalted Fire"], False),
        "combustion_slash": (["Code 07: Combustion Slash"], False),
        "shadow_weaver": (["Shadow Weaver"], False),
        "radiant_bonds": (["Radiant Bonds"], False),
        "celestial_prayer": (["Celestial Prayer"], False),
        "twilight_crown": (["Twilight Crown"], False),
        "elder_cure": (["Elder Cure"], False),
        # Chosen for cards without one. Codes where several weapons share the name
        "blazing_circlet": (["Spin"], False),
        "tornado_bash": (["AXE_004_02"], False),  # Axe: 1 Spin
        "silent_reaper": (["DAG_003_02"], False),  # Dagger: Diagonal Spin
        "bolt_of_light": (["BOW_001_02"], False),  # Bow: Front Shot
        "offense_buff": (["Offense Buff"], False),  # Limit Breaker
        # Only seen on the dragons, who have their own
        "ultimate": (["3 Spins"], False),
        "fire_breath": (["3 Spins"], False),
    },
    # The codes are the ones of the viewer's list for d210001_01. Names shared with the Prince's are played together with his.
    "midgardsormr_animations": {
        "idle": (["D21000101_000_01"], True),  # Idle
        "hit": (["D21000101_010_01"], False),  # Take Damage
        "attack": (["D21000101_100_01"], False),  # Quick Attack
        "cast": (["D21000101_104_01"], False),  # Roar
        "ultimate": (["D21000101_061_01"], False),  # Tornado Tail: same name as the card
        "shapeshift": (["D21000101_030_01"], False),  # Transform
    },
    # d210002_01
    "brunhilda_animations": {
        "idle": (["D21000201_000_01"], True),  # Idle
        "hit": (["D21000201_010_01"], False),  # Take Damage
        "attack": (["D21000201_100_01&ts=0.6"], False),  # Claw Attack, landing when Midgardsormr's does
        "cast": (["D21000201_107_01"], False),  # Roar
        "fire_breath": (["D21000201_101_01&ts=2>D21000201_101_03&dur=75&ts=2.5"], False),  # Flame Breath, without its long pause
        "ultimate": (["D21000201_060_01"], False),  # Muspelheim: same name as the card
        "shapeshift": (["D21000201_030_01"], False),  # Transform
    },
    # From the viewer's list for c100007_01
    "notte_animations": {
        "fly": (["CMN_MWM_23"], True),  # Fly
    },
}

EPS = 1e-4
TYPES = {"position": ("position_3d", 3), "quaternion": ("rotation_3d", 4), "scale": ("scale_3d", 3)}
ORDER = list(TYPES)


def load_names(dl_model):
    names = {}

    def walk(node):
        if isinstance(node, dict):
            if "name" in node and "code" in node:
                names.setdefault(node["name"], node["code"])
            for value in node.values():
                walk(value)
        elif isinstance(node, list):
            for value in node:
                walk(value)

    for file in NAME_LISTS:
        walk(json.loads((dl_model / "public" / "data" / file).read_text()))
    return names


def lerp(a, b, t):
    return [x + (y - x) * t for x, y in zip(a, b)]


def cut(keys, start, end):
    """The keys between start and end, with the values at both ends (nlerp is enough between two close keys)."""
    def at(time):
        previous = keys[0]
        for key in keys:
            if key[0] >= time:
                span = key[0] - previous[0]
                return lerp(previous[1], key[1], (time - previous[0]) / span) if span > 0 else key[1]
            previous = key
        return keys[-1][1]

    inside = [(t - start, v) for t, v in keys if start + EPS < t < end - EPS]
    return [(0.0, at(start)), *inside, (end - start, at(end))]


def load_clip(dl_model, code):
    """One clip of a chain: its length and its tracks, {(bone, property): [(time, value)]}."""
    name, *mods = code.split("&")
    mods = dict(m.split("=", 1) for m in mods if "=" in m and not m.startswith("@"))
    data = json.loads((dl_model / "public" / "animations" / f"{name}.json").read_text())
    speed = float(mods.get("ts", 1))
    part = [float(p) / 100 for p in mods.get("dur", "0-100").split("-")]
    start, end = (part if len(part) == 2 else [0.0, part[0]])
    start, end = start * data["duration"], end * data["duration"]

    tracks = {}
    for track in data["tracks"]:
        bone, prop = track["name"].rsplit(".", 1)
        if prop not in TYPES:
            continue
        size = TYPES[prop][1]
        values = track["values"]
        keys = [(t, values[i * size:(i + 1) * size]) for i, t in enumerate(track["times"])]
        if (start, end) != (0.0, data["duration"]):
            keys = cut(keys, start, end)
        tracks[bone, prop] = [(t / speed, v) for t, v in keys]
    return (end - start) / speed, tracks


def build(dl_model, code):
    length, merged = 0.0, {}
    for clip in code.split(">"):
        duration, tracks = load_clip(dl_model, clip)
        for key, keys in tracks.items():
            track = merged.setdefault(key, [])
            # The next clip starts right after the last key of the previous one, not on it
            track += [(length + (EPS if track and t == 0 else t), v) for t, v in keys]
        length += duration
    return length, merged


def simplify(keys):
    """A single key when the value never changes."""
    first = keys[0][1]
    if all(abs(a - b) < 1e-5 for _, v in keys for a, b in zip(v, first)):
        return [(0.0, first)]
    return keys


def number(value):
    return f"{value:.6g}" if abs(value) > 1e-7 else "0"


def main():
    dl_model = Path(sys.argv[1] if len(sys.argv) > 1 else "~/dl-model").expanduser()
    names = load_names(dl_model)

    OUT.mkdir(parents=True, exist_ok=True)
    for file, animations in LIBRARIES.items():
        print(f"{file}:")
        write_library(OUT / f"{file}.tres", dl_model, names, animations)


def write_library(path, dl_model, names, animations):
    clips = {}
    for name, (sources, loop) in animations.items():
        code = ">".join(names.get(source, source) for source in sources)
        length, tracks = build(dl_model, code)
        clips[name] = (length, loop, {k: simplify(v) for k, v in tracks.items()})
        print(f"  {name}: {code} ({length:.2f}s)")

    # A bone scaled by one animation needs a scale in all of them, or it would keep it. The others don't need any.
    scaled = {key for _, _, tracks in clips.values() for key, keys in tracks.items()
              if key[1] == "scale" and (len(keys) > 1 or any(abs(v - 1) > 1e-4 for v in keys[0][1]))}

    out = [f'[gd_resource type="AnimationLibrary" load_steps={len(clips) + 1} format=3]\n']
    for name, (length, loop, tracks) in clips.items():
        out.append(f'[sub_resource type="Animation" id="Animation_{name}"]')
        out.append(f'resource_name = "{name}"')
        out.append(f"length = {number(length)}")
        if loop:
            out.append("loop_mode = 1")
        kept = [k for k in sorted(tracks, key=lambda k: (k[0], ORDER.index(k[1]))) if k[1] != "scale" or k in scaled]
        for i, (bone, prop) in enumerate(kept):
            keys = ", ".join(", ".join([number(t), "1", *map(number, v)]) for t, v in tracks[bone, prop])
            out += [f'tracks/{i}/type = "{TYPES[prop][0]}"',
                    f"tracks/{i}/imported = false",
                    f"tracks/{i}/enabled = true",
                    f'tracks/{i}/path = NodePath("Skeleton3D:{bone}")',
                    f"tracks/{i}/interp = 1",
                    f"tracks/{i}/loop_wrap = true",
                    f"tracks/{i}/keys = PackedFloat32Array({keys})"]
        out.append("")
    out.append("[resource]")
    out.append("_data = {")
    out.append(",\n".join(f'&"{name}": SubResource("Animation_{name}")' for name in clips))
    out.append("}\n")
    path.write_text("\n".join(out))


if __name__ == "__main__":
    main()
