"""Reads Dragalia Lost's effects (.vfxb) into plain data that scenes/vfx/dl_effect.gd can play. Used by import_dl_effects.py.

The format isn't documented: this is what could be worked out from the files themselves. A .vfxb is a list of chunks (a 4-letter
tag written backwards, a length, the content padded to 4 bytes), whose "CMPS" one is LZ4 data with more of them:

- Tex, Mdl: the textures (DDS) and the meshes
- Unit: something that lives for some frames (60 a second). It either emits other units (Emit) or is drawn (Ptcl)
- Tmln: timelines, each a list of units to start at some frame
- SchA, SchT: which timeline to start, with the effect (A) or with the trigger of the same number, from 1 (T). 1 stops it

Any number in a unit can be a curve: see curve().
"""
import struct
from dataclasses import dataclass

# Chunks that are never a list of others, even when they look like one
BLOBS = {"ASTC", "ETC", "DXTC", "PVRT", "Data", "Key", "VxL", "IxD", "VxEL", "IxE", "Area", "VtxR", "Idx", "List", "Lbl", "Pnts",
         "AnmP", "SAv1", "VxSk", "IxSk"}

VERTEX_SIZE = 48  # Position (3 floats), normal, tangent and color (4 bytes each), then 6 sets of UVs (2 shorts each)
UV_SCALE = 1000.0

# What draws a unit, by its Ptcl's "PrV1"
KINDS = {2: "quad", 8: "quad", 9: "quad", 5: "mesh", 13: "mesh", 4: "particles", 6: "stripe", 12: "trail"}

# The swarm of small sprites ("particles"): its settings, by their name in the file
SWARM = {
    "type": "DTyp", "count": "CrCt", "interval": "CrI3", "life": "Life", "life_random": "LifR", "shape": "CrPT", "aim": "CrDT",
    "radius_min": "CrA1", "radius_max": "CrA2", "angle_min": "IjA1", "angle_max": "IjA2", "speed_min": "MSP1", "speed_max": "MSP2",
    "roll_min": "RIZ1", "roll_max": "RIZ2", "spin_min": "RSZ1", "spin_max": "RSZ2", "columns": "TCDU", "rows": "TCDV",
    "cell_frames": "TCAI", "linked": "bScL", "mesh": "CrMd",
}
SWARM_VECTORS = {
    "spread": ("GSSX", "GSSY", "GSSZ"), "gravity": ("MvAX", "MvAY", "MvAZ"), "drag": ("MvRX", "MvRY", "MvRZ"),
    "size_min": ("SIX1", "SIY1"), "size_max": ("SIX2", "SIY2"), "growth_min": ("SSX1", "SSY1"), "growth_max": ("SSX2", "SSY2"),
    "board": ("BSZX", "BSZY"),
}


@dataclass
class Effect:
    data: dict
    textures: list  # DDS files, in the order the data refers to them


def decompress_lz4(data, size):
    """A raw LZ4 block."""
    out = bytearray()
    i = 0

    def length(start):
        nonlocal i
        total = start
        if start == 15:
            while True:
                total += data[i]
                i += 1
                if data[i - 1] != 255:
                    break
        return total

    while i < len(data) and len(out) < size:
        token = data[i]
        i += 1
        literals = length(token >> 4)
        out += data[i:i + literals]
        i += literals
        if i >= len(data) or len(out) >= size:
            break
        offset = data[i] | data[i + 1] << 8
        i += 2
        for _ in range(length(token & 15) + 4):
            out.append(out[-offset])
    return bytes(out)


def _tag(raw):
    text = raw.rstrip(b"\0")[::-1]
    return text.decode() if text and text.isascii() and all(chr(c).isalnum() or c in b"._" for c in text) else None


def _chunks(data, start, end):
    """None if it isn't a list of chunks."""
    found = []
    while start + 8 <= end:
        tag, length = _tag(data[start:start + 4]), struct.unpack_from("<I", data, start + 4)[0]
        if tag is None or start + 8 + length > end:
            return None
        found.append((tag, start + 8, length))
        start += 8 + (length + 3 & ~3)
    return found if end - start < 4 else None


def _tree(data, start, end):
    nodes = []
    for tag, at, length in _chunks(data, start, end) or []:
        nested = tag not in BLOBS and length > 8 and _chunks(data, at, at + length)
        nodes.append((tag, _tree(data, at, at + length) if nested else data[at:at + length]))
    return nodes


def _number(raw):
    """Nothing tells integers from floats, but no integer here is as big as a float looks when read as one."""
    integer = struct.unpack("<i", raw)[0]
    return integer if abs(integer) < 100000 else round(struct.unpack("<f", raw)[0], 5)


def _numbers(node):
    return {tag: _number(value) for tag, value in node if isinstance(value, bytes) and len(value) == 4}


def curve(node):
    """A number, or a list that starts with its kind:
    ["random", base, from, to, one of the two only]
    ["ease", easing, before, after, delay, length, start, end, random added to the start, to the end]
    ["keys", before, after, [[kind, frame, value, tangent in, tangent out], ...]]
    ["loop", start, change per frame, min, max, random added to the change: from, to]
    """
    parts = dict(node)
    kind = _number(parts["PrVT"])
    if kind == 0:
        v = _numbers(parts["Cons"])
        if v["CoRS"] == 0 and v["CoRG"] == 0:
            return v["CoVl"]
        return ["random", v["CoVl"], v["CoRS"], v["CoRG"], v["CoRT"]]
    if kind == 1:
        v = _numbers(parts["Easi"])
        return ["ease", *(v[k] for k in ("EasC", "EaPr", "EaPo", "EaTO", "EaTL", "EaVS", "EaVE", "EaRS", "EaRE"))]
    if kind == 3:
        v = _numbers(parts["Loop"])
        return ["loop", *(v[k] for k in ("LpVB", "LpVV", "VMin", "VMax", "LpRS", "LpRE"))]
    inner = parts.get("FCuV") or parts.get("FCuR")
    v = _numbers(inner)
    raw = dict(inner).get("Key", b"")
    keys = [[struct.unpack_from("<i", raw, i)[0], *_rounded(struct.unpack_from("<4f", raw, i + 4))] for i in range(0, len(raw), 20)]
    return ["keys", v.get("BPre", 0), v.get("BPos", 0), keys] if keys else 0


def _rounded(values, digits=4):
    return [round(v, digits) for v in values]


def _vector(node):
    """None when there isn't any."""
    if not isinstance(node, list):
        return None
    parts = dict(node)
    vector = [curve(parts[axis]) for axis in "XYZ" if axis in parts]
    # Linked: the other two follow X
    return [vector[0]] * len(vector) if _number(parts["Link"]) == 1 else vector


def _color(node):
    if not isinstance(node, list):
        return None
    parts = dict(node)
    raw = dict(parts["Rgba"]).get("Key", b"")
    keys = [[struct.unpack_from("<i", raw, i)[0], *_rounded(struct.unpack_from("<4f", raw, i + 4), 3)] for i in range(0, len(raw), 20)]
    color = {"keys": keys}
    for name, tag in (("bright", "Brig"), ("r", "Red"), ("g", "Gree"), ("b", "Blue"), ("a", "Alph")):
        if (value := curve(parts[tag])) != 1.0:
            color[name] = value
    return None if color in ({"keys": []}, {"keys": [[0, 1.0, 1.0, 1.0, 1.0]]}) else color


def _mesh(vertices, indices):
    """Triangles, with the sets of UVs that differ from the first one (the others are copies of it)."""
    index = struct.unpack(f"<{len(indices) // 2}H", indices)
    count = len(vertices) // VERTEX_SIZE
    mesh = {"v": [], "i": list(index)}
    sets = [[] for _ in range(6)]
    alphas = []
    for at in range(0, count * VERTEX_SIZE, VERTEX_SIZE):
        mesh["v"] += _rounded(struct.unpack_from("<3f", vertices, at), 3)
        alphas.append(vertices[at + 23])
        shorts = struct.unpack_from("<12h", vertices, at + 24)
        for i, uvs in enumerate(sets):
            uvs += [shorts[i * 2] / UV_SCALE, shorts[i * 2 + 1] / UV_SCALE]
    mesh["uv"] = [sets[0], *([] if uvs == sets[0] else uvs for uvs in sets[1:])]
    while len(mesh["uv"]) > 1 and not mesh["uv"][-1]:
        mesh["uv"].pop()
    if any(alpha != 255 for alpha in alphas):
        mesh["a"] = [round(alpha / 255, 3) for alpha in alphas]
    return mesh


def _uv_set(node):
    parts = dict(node)
    scale, scroll = dict(parts["Scl"]), dict(parts["Scr"])
    link = _number(scale["Link"]) == 1
    x = curve(scale["X"])
    return [x, x if link else curve(scale["Y"]), curve(scroll["X"]), curve(scroll["Y"]), curve(parts["Rot"])]


def _layer(node):
    parts, v = dict(node), _numbers(node)
    layer = {"textures": list(parts["List"]), "wrap": [v.get("TBUT", v.get("TBT", 0)), v.get("TBVT", 0)]}
    if (number := curve(parts["TxNo"])) != 0:
        layer["number"] = number
    return layer, parts, v


def _drawing(node):
    v, parts = _numbers(node), dict(node)
    kind = KINDS.get(v["PrV1"])
    if kind is None:
        return None
    draw = {"kind": kind, "blend": v["DMod"], "order": v["DPri"], "layers": [],
            "uvs": [_uv_set(value) for tag, value in node if tag == "TUvS"][:max(1, v["UvSC"])]}
    for name, tag in (("size", "DwSz"), ("offset", "DwPs"), ("turn", "DwRt")):
        if (vector := _vector(parts.get(tag))) is not None:
            draw[name] = vector
    if (color := _color(parts.get("DwCl"))) is not None:
        draw["color"] = color
    for tag in ("TCo1", "TCo2", "TCo3"):
        if tag in parts:
            layer, _, numbers = _layer(parts[tag])
            layer |= {"uv": numbers["UvC"], "channels": numbers["TCST"], "mix": numbers["TCCT"], "mix_alpha": numbers["TCAT"]}
            if numbers["CScl"]:
                layer["boost"] = numbers["CScl"]
            draw["layers"].append(layer)
    if "TPlt" in parts:
        layer, inner, numbers = _layer(parts["TPlt"])
        draw["ramp"] = layer | {"shift": curve(inner["Offs"]), "alpha": numbers["PATT"], "channel": numbers["PPT"]}
    if "TDs1" in parts:
        layer, inner, numbers = _layer(parts["TDs1"])
        targets = [numbers[f"Tgt{i}"] for i in (1, 2, 3)]
        draw["warp"] = layer | {"uv": numbers["UvSt"], "targets": targets, "power": curve(inner["Pow"])}
    if "ATes" in parts:
        draw["cut"] = curve(parts["ATes"])  # 0 to 255

    data = parts["DatP"] if isinstance(parts["DatP"], list) else []
    numbers, inner = _numbers(data), dict(data)
    if kind == "quad":
        draw["extents"] = [numbers.get("SizX", 0.5), numbers.get("SizY", 0.5)]
        draw["pivot"] = [numbers.get("PvtX", numbers.get("PivX", 0)), numbers.get("PvtY", numbers.get("PivY", 0))]
        cells = [numbers.get("DivU", numbers.get("AtU1", 1)), numbers.get("DivV", numbers.get("AtV1", 1))]
        if cells != [1, 1] and numbers.get("bAt1", 1):
            draw["cells"] = [*cells, max(1, numbers.get("AnmI", numbers.get("AtI1", 1)))]
    elif kind == "mesh":
        if "VtxR" in inner:
            draw["mesh"] = _mesh(inner["VtxR"], inner["Idx"])
        elif "List" in inner:
            draw["model"] = inner["List"][0]
        else:
            return None
    elif kind == "particles":
        raw = _numbers(inner["MPDt"])
        swarm = {name: raw[tag] for name, tag in SWARM.items()}
        swarm |= {name: [raw[tag] for tag in tags] for name, tags in SWARM_VECTORS.items()}
        swarm["random_cell"] = bool(raw["bTAR"])
        swarm["colors"] = [[raw[f"CoF{i}"], *(raw[f"Co{c}{i}"] for c in "RGBA")] for i in (1, 2, 3, 4)]
        draw["swarm"] = swarm
    elif kind == "stripe":
        draw["stripe"] = {"width": curve(inner["Wid"]), "length": curve(inner["Len"]),
                          "colors": [_color(inner[tag]) for tag in ("ColH", "ColT")]}
    elif kind == "trail":
        draw["trail"] = {"points": max(2, numbers["PtCn"] * max(1, numbers["PtIv"])), "width": curve(inner["Wid"]),
                         "colors": [_color(inner[tag]) for tag in ("ColH", "ColC", "ColT")],
                         "widths": [curve(inner[tag]) for tag in ("WidH", "WidC", "WidT")]}
    return draw


def _emitter(node):
    parts, v = dict(node), _numbers(node)
    data = parts["DatE"] if isinstance(parts["DatE"], list) else []
    inner, numbers = dict(data), _numbers(data)
    children = []
    for tag, item in node:
        if tag == "GeUI":
            c = _numbers(item)
            if not c["bEbl"] or c["TgUI"] < 0:
                children.append(None)  # Still counts: the generators refer to them by number
                continue
            children.append({
                "unit": c["TgUI"], "count": c["GeIC"], "delay": c["GeSD"], "turn": [c["REIX"], c["REIY"], c["REIZ"]],
                "life": [c["OvLf"], c["Lif"], c["LifR"]], "stretch": c["bLfS"], "inherit": [c["ApbS"], c["ApbR"], c["ApbT"]],
            })
    generators = []
    for tag, item in node:
        if tag == "GeTI":
            g = _numbers(item)
            if g["Enbl"]:
                generators.append([g["TgtI"], g["StFr"], g["EdFr"], g["GnCn"], g["GnIv"], g["GnDI"]])
    emitter = {"shape": v["EmV1"], "children": children, "generators": generators}
    if "IjSp" in inner and (speed := curve(inner["IjSp"])) != 0:
        emitter["speed"] = speed
    if "RadO" in inner:
        emitter["radius"] = [curve(inner["RadI"]), curve(inner["RadO"])]
    elif "Rad" in inner:
        emitter["radius"] = [curve(inner["Rad"])] * 2
    if "MdlN" in numbers:
        emitter["model"] = numbers["MdlN"]
    if "Pnts" in inner:
        raw = inner["Pnts"]
        emitter["points"] = [_rounded(struct.unpack_from("<3f", raw, i), 3) for i in range(0, len(raw) // 16 * 16, 16)]
    if size := _vector(inner.get("Size")):
        emitter["size"] = size
    return emitter


def _unit(node):
    parts, v = dict(node), _numbers(node)
    unit = {"life": v["Life"], "facing": v["BDir"]}
    if v["LpEd"]:
        unit["loop"] = [v["LpSt"], v["LpEd"]]
    for name, tag in (("position", "Pos"), ("rotation", "Rot"), ("scale", "Scl")):
        if (vector := _vector(parts.get(tag))) is not None:
            unit[name] = vector
    if (color := _color(parts.get("Col"))) is not None:
        unit["color"] = color
    if "Emit" in parts:
        unit["emit"] = _emitter(parts["Emit"])
    elif "Ptcl" in parts and (draw := _drawing(parts["Ptcl"])) is not None and not _distorts(unit, draw):
        unit["draw"] = draw
    return unit


def _distorts(unit, draw):
    """Without any texture, and white or without a color: it's there to distort what's behind."""
    if draw["layers"] or draw["kind"] == "particles" and ("color" in draw or "color" in unit):
        return False
    colors = [color for color in (unit.get("color"), draw.get("color")) if color]
    return all(key[1:4] == [1.0, 1.0, 1.0] for color in colors for key in color["keys"])


def _schedule(nodes, tag):
    started = {}
    for number, node in enumerate(value for t, value in nodes if t == tag):
        v = _numbers(node)
        if v["TlNo"] >= 0:
            started[number] = [v["TlNo"], v["Dely"]]
    return started


def read(asset):
    """Everything in a .vfxb's data."""
    at = asset.index(b"SPMC") + 8
    size, compressed = struct.unpack_from("<II", asset, at + 8)
    raw = decompress_lz4(asset[at + 16:at + 16 + compressed], size)
    nodes = _tree(raw, 0, len(raw))

    textures = [parts.get("Data") or parts["DXTC"] for tag, node in nodes if tag == "Tex" for parts in [dict(node)]]
    models = []
    for tag, node in nodes:
        if tag == "Mdl":
            parts = dict(node)
            models.append(_mesh(parts["VxL"], parts["IxD"]) if "VxL" in parts else None)
    timelines = []
    for tag, node in nodes:
        if tag == "Tmln":
            items = [_numbers(item) for t, item in node if t == "TmlI"]
            # The others are events, which have no unit
            units = [[i["TgtI"], i["StFr"], i["EdFr"]] for i in items if i["bEna"] and i["Type"] == 0 and i["TgtI"] >= 0]
            timelines.append({"length": _numbers(node)["Len"], "units": units})
    data = {
        "units": [_unit(node) for tag, node in nodes if tag == "Unit"],
        "models": models,
        "timelines": timelines,
        "always": list(_schedule(nodes, "SchA").values()),
        "triggers": {number + 1: start for number, start in _schedule(nodes, "SchT").items()},
    }
    return Effect(data, textures)


def pruned(effect, triggers):
    """Only what these triggers start, with the textures it needs: an effect's file often has several attacks in it."""
    data = effect.data
    starts = data["always"] + [data["triggers"][t] for t in triggers if t in data["triggers"]]
    wanted, todo = set(), [unit for timeline, _ in starts for unit, *_ in data["timelines"][timeline]["units"]]
    while todo:
        number = todo.pop()
        if number in wanted or number >= len(data["units"]):
            continue
        wanted.add(number)
        todo += [child["unit"] for child in data["units"][number].get("emit", {}).get("children", []) if child]

    textures, models = {}, {}

    def keep(numbers, kept):
        return [kept.setdefault(n, len(kept)) for n in numbers]

    units = []
    for number, unit in enumerate(data["units"]):
        if number not in wanted:
            units.append(None)
            continue
        if emit := unit.get("emit"):
            if "model" in emit:
                emit["model"] = keep([emit["model"]], models)[0]
        if draw := unit.get("draw"):
            for layer in [*draw["layers"], draw.get("ramp"), draw.get("warp")]:
                if layer:
                    layer["textures"] = keep(layer["textures"], textures)
            if "model" in draw:
                draw["model"] = keep([draw["model"]], models)[0]
            if "swarm" in draw and draw["swarm"]["mesh"] >= 0:
                draw["swarm"]["mesh"] = keep([draw["swarm"]["mesh"]], models)[0]
        units.append(unit)
    return Effect(
        {**data, "units": units, "models": [data["models"][n] if n < len(data["models"]) else None for n in models],
         "triggers": {t: s for t, s in data["triggers"].items() if t in triggers}},
        [effect.textures[n] for n in textures if n < len(effect.textures)],
    )
