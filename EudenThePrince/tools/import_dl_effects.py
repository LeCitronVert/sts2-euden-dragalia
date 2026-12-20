"""Gives the models' animations the effects they have in Dragalia Lost: slashes, projectiles, explosions...

Every animation of import_dl_animations.py's LIBRARIES gets its own, found from its code. So for a new card: add its animation
there, run that script, then this one. Nothing else to write: scenes/vfx/dl_effects.gd plays what's in effects/ by itself.
When the summary says "nothing found", or the effect doesn't fit, choose an action in ACTIONS. When only a part of it doesn't,
change its size in RESIZED.

How it finds them:
- The game's master tables and action files (github.com/RaenonX-DL/dragalia-data-depot) say which effects each attack starts,
  when and where. An animation's code has the character or dragon it's from, or is the name of a generic action
- The manifest (github.com/DragaliaLostRevival/DragaliaManifests) gives the hash of the bundle each effect is in
- The bundles are still served by the fan servers' CDN. dl_vfxb.py reads the effects in them

Writes effects/<library>.json (what each animation starts), effects/<effect>.json and images/vfx/dl/*.png. Files that aren't
used anymore are deleted from these two folders. Also extracts the textures of the scenes made by hand (SCENE_TEXTURES).

Usage: python3 tools/import_dl_effects.py [path to dl-model, default ~/dl-model] [--cache folder] [--list part of a name]
--list doesn't import anything: it shows the actions whose name has this text, and their effects. The names of the generic ones
start with the weapon or CMN ("SWD_CMB_01", "DAG_BUR_03"), the dragons' with their id ("D000201_000_00").
Needs UnityPy (pip install UnityPy), which brings Pillow, and curl.
"""
import argparse
import hashlib
import io
import json
import re
import subprocess
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import UnityPy
from PIL import Image

import dl_vfxb
from import_dl_animations import LIBRARIES, load_names

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "EudenThePrince" / "effects"
IMAGES = ROOT / "EudenThePrince" / "images" / "vfx"
TEXTURES = IMAGES / "dl"

CDN = "https://cdn.minty.sbs/dl/assetbundles/universe"
MANIFEST = ("https://raw.githubusercontent.com/DragaliaLostRevival/DragaliaManifests/HEAD/"
            "Android/20221002_y2XM6giU6zz56wCm/assetbundle.manifest.json")
DEPOT = "https://raw.githubusercontent.com/RaenonX-DL/dragalia-data-depot/HEAD/assets/"
DEPOT_FILES = "https://api.github.com/repos/RaenonX-DL/dragalia-data-depot/git/trees/HEAD:assets?recursive=1"

# The actions to use instead of the one found, or when there's none: {library: {animation: [(action id, when its first effect
# starts in the animation, in seconds. None for the action's own times)]}}. No action for no effect.
ACTIONS = {
    "prince_animations": {
        "cast": [(683003, None)],  # The buffs have several, depending on what they raise: defense for Defense Buff
        "powerup": [(182000, None)],  # Its own has music notes
        "offense_buff": [(182000, None)],
        # Their own are as big as skills', and only exist with elements. Many cards use these: the usual sword slashes
        "attack_double": [(100000, 0.2), (100001, 0.6)],
        "attack_multi": [(100002, 0.15), (100002, 0.45), (100002, 0.75)],
        "bolt_of_light": [(611104, None)],  # The one without an element has no effect: light's
        # Generic skills without an effect of their own: from the same weapon's usual attacks
        "blazing_circlet": [(100002, 0.5)],
        "silent_reaper": [(300002, 0.75)],
        "lightstream_shot": [(900005, 0.3)],
        "dragons_claw": [(512000, 0.85)],
        "sacred_blade": [(200005, 0.2)],
        "parrying_slash": [(191233, 1.6)],  # The counter is its last part
        "counter_fang": [(491370, None), (491371, None)],  # In two actions
        "renegade_dragonfall": [(391201, None)],  # Only exists once Bellina is transformed: not one of her two skills
        # Only seen on the dragons
        **{name: [] for name in ("ultimate", "fire_breath", "thunder_bolt", "killer_shadow", "gold_fumble", "primal_sweep",
                                 "celestial_skewer", "angelic_jab", "holy_oppression")},
    },
    # These attacks are from the raids, where the dragon is the enemy: the ones of the dragon players turn into
    "midgardsormr_animations": {"attack": [(99910010, 0.85)]},
    "brunhilda_animations": {"attack": [(10002140, 0.85)], "fire_breath": []},  # Made by hand: scenes/vfx/fire_breath.tscn
    "jupiter_animations": {"attack": [(10004140, 0.85)]},
    "mercury_animations": {"attack": [(10003140, 0.85)], "ultimate": [(10003150, None)]},
    "zodiark_animations": {"attack": [(10005140, 0.85)], "killer_shadow": [(10005142, 0.8)]},
    "elysium_animations": {"holy_oppression": [(10173170, 0.6)]},
}

# {effect: {name in images/vfx: which of its textures, from 1}}
SCENE_TEXTURES = {
    # Brunhilda's attacks (001 to 003) and Muspelheim (004 to 007)
    "EFF_DRG_21000201_001": {"fire_ramp": 1, "fire_sparks": 4, "fireball": 6},  # The sparks are 2x2
    "EFF_DRG_21000201_003": {"fire_burst": 15},
    "EFF_DRG_21000201_004": {"fire_puff": 4},
    "EFF_DRG_21000201_005": {"fire_cloud": 2},
}

# The mod has no elements: most generic attacks have a version without any. Otherwise light's (they're in the game's order)
RESIZED = {  # {(effect, number of the unit in it): size}. 0 to leave it out
    # Flashes as big as the screen, which is much closer than in Dragalia Lost
    ("EFF_DRG_21002201_001", 0): 0.35, ("EFF_DRG_21015401_001", 1): 0.35, ("EFF_BOW_04s0101_001", 31): 0.5,
    ("EFF_DRG_21013101_002", 3): 0.35, ("EFF_DRG_21016401_002", 32): 0.4,
    ("EFF_DRG_21016301_001", 21): 0, ("EFF_DRG_21016501_001", 32): 0,  # Flat slabs, next to the model
    ("EFF_KAT_04s0302_003", 0): 0,  # A plain disc
    ("EFF_DAG_04s0205_001", 28): 0,  # A glow that ends up far behind the enemies
}
ELEMENT = 3
# The weapons' usual attacks are a single effect instead, with a trigger for each element: these 5, then the one without any
FIRST_ELEMENT_TRIGGER, NEUTRAL_TRIGGER = 8, 13

MOTION, EFFECT = 2, 11
# Where effects start (the game's GeneratePos)
PLACES = {0: "root", 1: "bone", 6: "ground", 2: "target", 4: "target", 5: "target", 7: "target"}
# Those that fall from the sky start this high, in meters
SKY = 4.0
# Offsets further than this would be behind the camera, or out of the screen
TOO_FAR = 6.0
MAX_SAME = 4  # Some attacks fire dozens of the same projectile at once


class Source:
    """The game's files, downloaded once."""

    def __init__(self, cache):
        self.cache = cache
        cache.mkdir(parents=True, exist_ok=True)
        self.files = {Path(f["path"]).name: f["path"] for f in json.loads(self.get("depot_files.json", DEPOT_FILES))["tree"]
                      if "/playeraction/" in f["path"]}
        self.bundles = {}
        self._index(json.loads(self.get("manifest.json", MANIFEST)))
        self.names = {a["_Id"]: a["_ActionName"] for a in self.master("PlayerAction")}

    def get(self, name, url):
        path = self.cache / name
        if not path.exists():
            # Not urllib: Python often has no certificates on macOS. Renamed once complete, so a failed download isn't kept
            partial = path.with_name(path.name + ".part")
            subprocess.run(["curl", "-fsSL", "--retry", "3", "-o", partial, url], check=True)
            partial.replace(path)
        return path.read_bytes()

    def _index(self, node):
        if isinstance(node, dict):
            if "name" in node and "hash" in node:
                if node["name"].startswith("effect/"):
                    for asset in node.get("assets", []):
                        name = asset.rsplit("/", 1)[-1]
                        if name.lower().endswith(".vfxb.bytes"):
                            self.bundles[name[:-len(".vfxb.bytes")].upper()] = (node["name"].rsplit("/", 1)[-1], node["hash"])
                return
            node = list(node.values())
        if isinstance(node, list):
            for value in node:
                self._index(value)

    def master(self, name):
        return json.loads(self.get(f"{name}.json", f"{DEPOT}_gluonresources/resources/master/{name}.json"))["dict"]["entriesValue"]

    def action(self, number):
        """Its commands, in order. None when there's no such action."""
        name = f"PlayerAction_{number:08d}.prefab.json"
        if name not in self.files:
            return None
        commands = []

        def walk(node):
            if isinstance(node, dict):
                if "commandType" in node and "_seconds" in node:
                    commands.append(node)
                    return
                node = list(node.values())
            if isinstance(node, list):
                for value in node:
                    walk(value)

        walk(json.loads(self.get(name, DEPOT + self.files[name])))
        return sorted(commands, key=lambda c: c["_seconds"])

    def has(self, effect):
        return effect.upper() in self.bundles

    def bundle(self, effect):
        name, digest = self.bundles[effect.upper()]
        self.get(f"{name}.bundle", f"{CDN}/{digest[:2]}/{digest}")
        return self.cache / f"{name}.bundle"


class Finder:
    """From an animation's code to the action that plays it in the game."""

    def __init__(self, source):
        self.source = source
        self.skills = {s["_Id"]: s for s in source.master("SkillData")}
        self.characters = {(c["_BaseId"], c["_VariationId"]): c for c in source.master("CharaData")}
        self.dragons = {(d["_BaseId"], d["_VariationId"]): d for d in source.master("DragonData")}

    def _skill(self, owner, number):
        skill = self.skills.get(owner.get(f"_Skill{number}") if owner else None, {})
        return [action for action in [skill.get("_ActionId1")] if action]

    def find(self, code):
        if m := re.match(r"[A-Z]{3}_SKL_(\d\d)_\d\d_(\d{6})(\d\d)", code):
            return self._skill(self.characters.get((int(m[2]), int(m[3]))), int(m[1]))
        if m := re.match(r"D(21\d{4})(\d\d)_0(\d)(\d)", code):
            dragon = self.dragons.get((int(m[1]), int(m[2])))
            if dragon and m[3] == "6":
                return self._skill(dragon, 1)
            if dragon and m[3] == "4":
                return [dragon["_DefaultSkill"] + int(m[4])]
            return []
        if re.match(r"[A-Z]{3}_00\d_0\d$", code):
            return sorted(number for number, name in self.source.names.items() if name.startswith(code))[:1]
        return []


def clips_of(dl_model, code):
    """The clips of an animation: (last two digits of the name, where it starts, its length, its speed, skipped from its start)."""
    clips, start = [], 0.0
    for clip in code.split(">"):
        name, *mods = clip.split("&")
        mods = dict(m.split("=", 1) for m in mods if "=" in m and not m.startswith("@"))
        duration = json.loads((dl_model / "public" / "animations" / f"{name}.json").read_text())["duration"]
        part = [float(p) / 100 for p in mods.get("dur", "0-100").split("-")]
        begin, end = part if len(part) == 2 else (0.0, part[0])
        speed = float(mods.get("ts", 1))
        number = re.search(r"_SKL_\d\d_(\d\d)", name) or re.search(r"_(\d\d)$", name)
        length = (end - begin) * duration / speed
        clips.append((number[1] if number else "", start, length, speed, begin * duration))
        start += length
    return clips


def retime(clips, motions, seconds):
    """When something of the action happens in our animation, whose clips may be faster or without the game's pauses: (when, speed)."""
    state, since = next(((s, t) for t, s in reversed(motions) if t <= seconds + 1e-3), ("", 0.0))
    number = re.search(r"_(\d\d?)$", state)
    number = number[1].zfill(2) if number else ""
    clip = next((c for c in clips if len(clips) > 1 and c[0] == number), None)
    if clip is None:
        # The same order, then
        order = sorted({t for t, _ in motions})
        clip = clips[min(order.index(since) if since in order else 0, len(clips) - 1)]
    _, start, length, speed, skipped = clip
    return start + min(max(0.0, seconds - since - skipped) / speed, length), speed


def rounded(vector):
    return [round(vector[axis], 3) for axis in "xyz"]


def effect_name(source, node, key="_effectName", elements="_elementalEffectName"):
    name = node.get(key) or ""
    if not source.has(name):
        options = node.get(elements) or []
        name = options[ELEMENT] if len(options) > ELEMENT else ""
    return name if source.has(name) else None


def projectiles(node, hit=None):
    """The bullets in a command: they may be children of it."""
    if isinstance(node, dict):
        if "_effectName" in node and "_bulletSpeed" in node:
            yield node
            return
        node = [value for key, value in node.items() if "itEffect" not in key and key != "_arrangeBullet"]
    if isinstance(node, list):
        for value in node:
            yield from projectiles(value)


def started_by(source, command):
    """What a command starts, without its time."""
    if command["commandType"] == EFFECT:
        if not (name := effect_name(source, command)):
            return
        offset = rounded(command["_offsetPos"])
        place = PLACES.get(command["_generatePos"], "root")
        if max(map(abs, offset)) > TOO_FAR:
            return
        spawn = {"effect": name, "trigger": command["_effectTriggerIdx"], "place": place, "offset": offset}
        if place == "bone":
            spawn["bone"] = command["_attachNodeName"]
            spawn["turns"] = command["_followRotType"] != 0
        if any(turn := rounded(command["_offsetRot"])):
            spawn["turn"] = turn
        if command["_isFollowing"]:
            spawn["follows"] = True
        scale = command["_offsetScale"]["x"]
        if scale not in (0, 1):
            spawn["scale"] = round(scale, 3)
        if command["_duration"] > 0:
            spawn["lasts"] = command["_duration"]
        yield spawn
        return

    for bullet in projectiles(command):
        if not (name := effect_name(source, bullet)):
            continue
        offset = rounded(bullet.get("_offsetPos") or {"x": 0, "y": 0, "z": 0})
        spawn = {"effect": name, "trigger": bullet["_effectTriggerIdx"], "offset": offset}
        if offset[1] >= SKY:
            spawn["place"] = "sky"
        elif bullet["_bulletSpeed"] > 0:
            spawn["place"] = "shot"
            if bone := bullet.get("_generateNodeName"):
                spawn["bone"] = bone
        else:
            # The ones that don't move are explosions and areas, around the enemies here
            spawn["place"] = "target"
            spawn["offset"] = [0, offset[1], 0]
        scale = (bullet.get("_offsetScale") or {"x": 1})["x"]
        if scale not in (0, 1):
            spawn["scale"] = round(scale, 3)
        for key in ("_hitEffect", "_hitEffectGround"):
            if spawn["place"] in ("shot", "sky") and "hit" not in spawn and (hit := bullet.get(key)):
                if name := effect_name(source, hit):
                    spawn["hit"] = {"effect": name, "trigger": hit["_effectTriggerIdx"]}
        yield spawn


def spawns_of(source, actions, clips):
    """What an animation starts, in order. None when its actions don't exist."""
    found, exists = [], False
    for number, first in actions:
        commands = source.action(number)
        if commands is None:
            continue
        exists = True
        motions = [(c["_seconds"], c.get("_motionState") or "") for c in commands if c["commandType"] == MOTION]
        spawns = []
        for command in commands:
            for spawn in started_by(source, command):
                at, speed = retime(clips, motions, command["_seconds"])
                if "lasts" in spawn:
                    end, _ = retime(clips, motions, command["_seconds"] + spawn["lasts"])
                    spawn["lasts"] = round(end - at, 3)
                spawns.append({"at": round(at, 3), **({"speed": speed} if speed != 1 else {}), **spawn})
        if first is not None and spawns:
            shift = first - min(s["at"] for s in spawns)
            for spawn in spawns:
                spawn["at"] = round(spawn["at"] + shift, 3)
        found += spawns
    if not exists:
        return None
    kept, same = [], {}
    for spawn in sorted(found, key=lambda s: s["at"]):
        key = (spawn["at"], spawn["effect"], spawn["trigger"])
        same[key] = same.get(key, 0) + 1
        if same[key] <= MAX_SAME and spawn not in kept:
            kept.append(spawn)
    return kept


def trigger_of(effect, number):
    """The trigger to use: the game replaces the one of the weapons' usual attacks by the character's element."""
    triggers = effect["triggers"]
    if number in triggers or NEUTRAL_TRIGGER not in triggers:
        return number
    # Some have nothing without an element: they use the first one's
    if triggers[NEUTRAL_TRIGGER] == triggers.get(FIRST_ELEMENT_TRIGGER):
        return FIRST_ELEMENT_TRIGGER + ELEMENT
    return NEUTRAL_TRIGGER


def save_texture(dds, folder, name=None):
    """As a PNG. Its name is its content's hash: many effects share the same ones."""
    image = Image.open(io.BytesIO(dds)).convert("RGBA")
    name = name or hashlib.md5(image.tobytes() + str(image.size).encode()).hexdigest()[:12]
    path = folder / f"{name}.png"
    if not path.exists():
        image.save(path, optimize=True)
    return name


def read_effects(source, names):
    """{name: the effect's data}"""
    by_bundle = {}
    for name in names:
        by_bundle.setdefault(source.bundles[name.upper()][0], []).append(name)
    with ThreadPoolExecutor(6) as pool:
        list(pool.map(source.bundle, [group[0] for group in by_bundle.values()]))
    effects = {}
    for group in by_bundle.values():
        wanted = {name.upper(): name for name in group}
        for item in UnityPy.load(str(source.bundle(group[0]))).objects:
            if item.type.name != "TextAsset":
                continue
            asset = item.read()
            if name := wanted.get(asset.m_Name.removesuffix(".vfxb").upper()):
                effects[name] = asset.m_Script.encode("utf-8", "surrogateescape")
    return effects


def write(path, data):
    path.write_text(json.dumps(data, separators=(",", ":")) + "\n")


def remove_unused(folder, pattern, used):
    for path in folder.glob(pattern):
        if path.name not in used:
            path.unlink()
            path.with_name(path.name + ".import").unlink(missing_ok=True)
            print(f"Removed {path.relative_to(ROOT)}")


def list_actions(source, text):
    for number, name in sorted(source.names.items()):
        if text.lower() in name.lower() and (commands := source.action(number)) is not None:
            effects = [f"{c['_seconds']:.2f}s {s['effect']}:{s['trigger']} ({s['place']})"
                       for c in commands for s in started_by(source, c)]
            print(f"{number} {name}: {', '.join(effects) or 'no effect'}")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("dl_model", nargs="?", default="~/dl-model")
    parser.add_argument("--cache", type=Path, default=Path.home() / ".cache" / "dl-effects", help="where to keep the downloads")
    parser.add_argument("--list", metavar="TEXT", help="show the actions with this in their name, and their effects")
    args = parser.parse_args()
    source = Source(args.cache)
    if args.list:
        list_actions(source, args.list)
        return

    dl_model = Path(args.dl_model).expanduser()
    names, finder = load_names(dl_model), Finder(source)
    OUT.mkdir(exist_ok=True)
    TEXTURES.mkdir(parents=True, exist_ok=True)
    tables = {}
    for library, animations in LIBRARIES.items():
        print(f"{library}:")
        table = tables[library] = {}
        for animation, (codes, _) in animations.items():
            code = ">".join(names.get(c, c) for c in codes)
            chosen = ACTIONS.get(library, {}).get(animation)
            actions = [(number, None) for number in finder.find(code)] if chosen is None else chosen
            if not actions:
                continue
            spawns = spawns_of(source, actions, clips_of(dl_model, code))
            if not spawns:
                print(f"  {animation}: nothing found (action {actions})")
                continue
            table[animation] = spawns
            print(f"  {animation}: {', '.join(dict.fromkeys(s['effect'] for s in spawns))}")

    # Every time one is used: those on the enemies come with the projectile that hits them
    uses = [part for table in tables.values() for spawns in table.values() for s in spawns for part in (s, s.get("hit")) if part]
    assets = read_effects(source, [*dict.fromkeys(use["effect"] for use in uses), *SCENE_TEXTURES])
    effects = {name: dl_vfxb.read(asset) for name, asset in assets.items()}
    triggers = {}
    for use in uses:
        use["trigger"] = trigger_of(effects[use["effect"]].data, use["trigger"])
        triggers.setdefault(use["effect"], set()).add(use["trigger"])

    written, images = set(), set()
    for library, table in tables.items():
        if table:
            write(OUT / f"{library}.json", table)
            written.add(f"{library}.json")
    for name, used in sorted(triggers.items()):
        for (resized, number), size in RESIZED.items():
            if resized == name:
                effects[name].data["units"][number]["resize"] = size
        effect = dl_vfxb.pruned(effects[name], used | {1})
        textures = [save_texture(dds, TEXTURES) for dds in effect.textures]
        images |= {f"{texture}.png" for texture in textures}
        write(OUT / f"{name}.json", {"textures": textures, **effect.data})
        written.add(f"{name}.json")
    for name, wanted in SCENE_TEXTURES.items():
        textures = effects[name].textures
        for image, number in wanted.items():
            save_texture(textures[number - 1], IMAGES, image)
    remove_unused(OUT, "*.json", written)
    remove_unused(TEXTURES, "*.png", images)
    print(f"{len(triggers)} effects, {len(images)} textures")


if __name__ == "__main__":
    main()
