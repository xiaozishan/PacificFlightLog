"""Reduce Ten-Go's StreamingAssets PNGs in a disposable Android project copy.

From TenGo use .venv/Scripts/python.exe work/MobileAssets.py --assets .../Player/Assets
Only add --aliases when Cargo resolves MobileAliases.txt in the APK. With that
option each tab-separated row maps a missing model PNG to a byte-identical PNG.
No change to the editor project, mesh packs, model descriptions or raw data.
"""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import os
from pathlib import Path
import re
import stat
import sys
import tempfile
from collections import defaultdict
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass

from PIL import Image, __version__ as PIL_VERSION

WORK = Path(__file__).resolve().parent
CACHE = WORK / "mobile-asset-check" / "cache"
ALIAS_FILE = "MobileAliases.txt"
NAME = re.compile(r"[A-Za-z0-9_-]+\.png\Z", re.ASCII)
MIB = 1024 * 1024
AIR = set("b25b b25d b25bl b25dl f4u f4ul hellcat jake kate katel mariner sb2c sb2cl tbm tbml".split())
SHIPS = set("""akagi asashimo bataan bb37 bb43 bb46 bb48 belleauwood bennington bunkerhill
    cabot cd194 cv8 essex fuyuzuki hackleback hamakaze hanazuki hancock hatsushimo hornet
    intrepid isokaze kasumi kaya langley maki maru sanjacinto shiga suzutsuki threadfin
    yahagi yamato yamatohelm yorktown yukikaze""".split())
HOME = set("""yamato yahagi isokaze hamakaze yukikaze kasumi hatsushimo asashimo fuyuzuki
              suzutsuki f4u f4ul sb2cl tbml""".split())
CARRIERS = set("""bunkerhill essex bataan cabot hornet hancock bennington belleauwood
                  sanjacinto yorktown intrepid langley""".split())

# Max long edge. All panel sizes remain divisible by their tile grids.
# Coast shader samples both sheets as RGB albedo. Height and runway geometry
# remain in Coast.bin. New, unrecognised and explicitly linear maps pass through.
STANDALONE = {
    "BalaoPlates": ("instruments", 1280), "ScoutPanels": ("instruments", 1792),
    "NavyPanel": ("instruments", 1280), "NavyPanel_US": ("instruments", 1280),
    "CoastLand": ("coast", 1536), "CoastField": ("coast", 2040),
    "skin-pilot": ("faces", 1280), "skin-mentor": ("faces", 1280),
    "skin-rating": ("faces", 1024), "skin-locks": ("faces", 1024),
    "skin-teeth": ("faces", 512), "skin-grey": ("faces", 512),
    "skin-iris": ("faces", 512), "skin-brow": ("faces", 512),
    "skin-lash": ("faces", 512), "VF84": ("markings", 0),
}


def check(ok, msg):
    if not ok:
        raise ValueError(str(msg))


def ordinary(path: Path, directory=False):
    """No resolution through junctions, symlinks or special files."""
    mode = path.lstat()
    expected = stat.S_ISDIR if directory else stat.S_ISREG
    check(expected(mode.st_mode) and not (
        getattr(mode, "st_file_attributes", 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT
    ), f"Expected a normal {'directory' if directory else 'file'} at {path}")


def project_directory(raw: Path) -> Path:
    check(".." not in raw.parts, "Give the copy path directly, without '..'.")
    assets = raw.absolute()
    check(assets.name == "Assets" and assets.parent.name == "Player",
          "Expected a disposable .../Player/Assets copy, never the Unity project.")
    ordinary(assets, True)
    ordinary(assets.parent, True)
    check(assets.resolve(strict=True) == assets, "Refusing a redirected project path.")
    check(assets.name == "Assets" and assets.parent.name == "Player" and
          "unity" not in {part.casefold() for part in assets.parts},
          "This path does not name a standalone Player project.")
    folder = assets / "StreamingAssets"
    ordinary(folder, True)
    for name in ("Coast.bin", "f4u.json", "f4u.bin", "yamato.json", "VF84.png", "VF84Height.bytes"):
        ordinary(folder / name)
    check((folder / "VF84Height.bytes").stat().st_size == 384 * 672, "Unexpected VF84Height dimensions.")
    check((folder / "Coast.bin").stat().st_size > 16, "Invalid Coast.bin")
    with (folder / "Coast.bin").open("rb") as f:
        check(f.read(4) == b"SAOC", "Coast.bin header mismatch")
    return folder


def atomic(path: Path, payload: bytes):
    """Replace only this directory entry, never write through to a linked input."""
    if os.path.lexists(path):
        ordinary(path)
    with tempfile.NamedTemporaryFile(dir=path.parent, prefix=".tmp-mobile-", delete=False) as tmp:
        temp = Path(tmp.name)
        try:
            tmp.write(payload)
            tmp.close()
            temp.replace(path)
        finally:
            tmp.close()
            temp.unlink(missing_ok=True)


def rules(model: str, number: int, tex: dict, mats: list[dict]):
    used = [m for m in mats if number in (m["tex"], m["bump"])]
    if tex.get("linear"):
        return "linear data", 0
    if not used:
        return "preserved", 0
    if any(m["name"] == "panelInstrument" for m in used):
        return "instruments", 2048 if model == "f4u" else 1280
    if any(m["name"] in {"propBlur", "propDisk"} for m in used):
        return "aircraft", 0
    if model in AIR:
        if model in ("f4ul", "katel", "b25bl", "b25dl", "hellcat", "mariner", "jake"):
            return "aircraft", 768
        return "aircraft", 2048 if model == "f4u" else 1024
    if model in {"yamato", "yamatohelm"}:
        return "ships", 768 if number == 0 else 1536
    if model in CARRIERS and model != "bunkerhill":
        # The other eleven carriers usually remain a kilometre or more from
        # the camera. Leave more texels on the hero ship and launch surfaces.
        if any(m["name"] == "CVL_Wood" for m in used):
            return "ships", 1024
        if any("甲板" in m["name"] for m in used):
            return "ships", 1536
        return "ships", 384 if tex.get("wrap") else 768
    if model in SHIPS:
        # Shared escorts and submarines bind the same images in different
        # orders. Select by material use rather than texture slot number.
        if any(m["name"] in {"Light grey fittings", "Non-slip deck", "Weathered teak"} for m in used):
            return "ships", 512
        if any(m["name"] == "Escort shell" for m in used):
            return "ships", 1024
        if any(("甲板" in m["name"] or m["name"] == "CVL_Wood") for m in used):
            return "ships", 2048 if model in CARRIERS | {"cv8", "akagi", "maru"} else 768
        return "ships", 1024 if number in (0, 1) else 768
    return "preserved", 0


@dataclass(frozen=True)
class Role:
    family: str
    limit: int
    model: str = ""
    linear: bool = False
    repeat: bool = False


def describe(folder: Path):
    roles = {}
    for file in sorted(folder.glob("*.json")):
        if file.stem not in AIR | SHIPS:
            continue
        ordinary(file)
        data = json.loads(file.read_bytes())
        count = len(data["textures"])
        for mat in data["materials"]:
            check(all(-1 <= mat[key] < count for key in ("tex", "bump")), f"Bad texture ID in {file}")
        for i, tex in enumerate(data["textures"]):
            name = f"{file.stem}_{i}.png"
            roles[name] = Role(*rules(file.stem, i, tex, data["materials"]), file.stem,
                               bool(tex.get("linear")), bool(tex.get("wrap")))
    return roles


def read_aliases(folder: Path, roles, enabled):
    p = folder / ALIAS_FILE
    aliases = {}
    if os.path.lexists(p):
        ordinary(p)
        for row in p.read_text(encoding="ascii").splitlines():
            parts = row.split("\t")
            check(len(parts) == 2 and all(k in roles and NAME.fullmatch(k) for k in parts),
                  f"Unsafe or unrecognised alias in {ALIAS_FILE}")
            a, b = parts
            check(a != b and a not in aliases, "Repeated or recursive alias")
            if not os.path.lexists(folder / a):
                aliases[a] = b
        for a, b in aliases.items():
            ordinary(folder / b)
            check(b not in aliases, f"Indirect alias {a}")
        check(enabled or not aliases, "This project already uses --aliases. Start from a fresh copy or use --aliases.")
    return aliases


def sha(data):
    return hashlib.sha256(data).hexdigest()


def mip_bytes(size):
    # LoadImage PNG -> RGBA32. Count each mip explicitly, also for rectangular atlases.
    w, h = size
    total = 0
    while True:
        total += 4 * w * h
        if w == h == 1:
            return total
        w, h = max(1, w // 2), max(1, h // 2)


def dimensions(blob):
    with Image.open(io.BytesIO(blob), formats=("PNG",)) as pic:
        return pic.size, pic.mode


def prepare_cache():
    for d in (CACHE.parent, CACHE):
        d.mkdir(exist_ok=True)
        ordinary(d, True)


def resize(blob: bytes, digest: str, target, cache: bool):
    recipe = f"png-v1:{PIL_VERSION}:{digest}:{target[0]}x{target[1]}".encode("ascii")
    record = CACHE / (sha(recipe) + ".cache")
    if cache and os.path.lexists(record):
        ordinary(record)
        data = record.read_bytes()
        if (len(data) > 32 and hashlib.sha256(data[32:]).digest() == data[:32]
                and dimensions(data[32:])[0] == target):
            return data[32:], True
    with Image.open(io.BytesIO(blob), formats=("PNG",)) as src:
        check(src.mode in {"RGB", "RGBA"} and "transparency" not in src.info,
              f"Unsupported colour format {src.mode}")
        # Pillow resamples RGBA in premultiplied form, avoiding dark edges
        # at lashes, instrument cutouts and hair. Keep all useful alpha values.
        if src.mode == "RGBA" and src.getchannel("A").getextrema() == (255, 255):
            src = src.convert("RGB")
        picture = src.resize(target, Image.Resampling.LANCZOS)
        buf = io.BytesIO()
        picture.save(buf, format="PNG", compress_level=5)
        output = buf.getvalue()
        with Image.open(io.BytesIO(output), formats=("PNG",)) as test:
            test.load()
            check(test.size == target and test.mode == src.mode, "Invalid resized texture")
    if cache:
        atomic(record, hashlib.sha256(output).digest() + output)
    return output, False


def budget(roles, info, names):
    unique = {}
    for name in names:
        role = roles[name]
        digest, dims, _ = info[name]
        # Hangar shares texture objects using file content, colour space and
        # wrap. Standalone sheets have their own C# caches.
        key = (digest, role.linear, role.repeat) if role.model else name
        unique[key] = mip_bytes(dims)
    return sum(unique.values()) / MIB


def run(args):
    folder = project_directory(args.assets)
    roles = describe(folder)
    old_aliases = read_aliases(folder, roles, args.aliases)
    disk = {}
    for p in sorted(folder.glob("*.png")):
        ordinary(p)
        check(NAME.fullmatch(p.name), f"Unexpected texture filename {p.name}")
        roles.setdefault(p.name, Role(*STANDALONE.get(p.stem, ("preserved", 0))))
        data = p.read_bytes()
        size, _ = dimensions(data)
        disk[p.name] = sha(data), size, len(data)
    check(set(roles) == (disk.keys() | old_aliases.keys()),
          "Missing model textures: " + ", ".join(sorted(roles.keys() - disk.keys() - old_aliases.keys())))
    check(disk["VF84.png"][1] == (1024, 1792), "VF84 has a fixed 1024 x 1792 grid.")
    before = {k: disk[old_aliases.get(k, k)] for k in roles}
    groups = defaultdict(list)
    for name, (digest, _, _) in sorted(before.items()):
        groups[digest].append(name)
    if not args.no_cache and not args.dry_run:
        prepare_cache()

    # One source may be shared by a low-detail model and a cockpit view.
    # Take the most demanding size. Never merge two similar-looking textures.
    def process(item):
        digest, names = item
        name = old_aliases.get(names[0], names[0])
        _, size, _ = disk[name]
        limits = [roles[n].limit for n in names]
        if not min(limits) or max(size) <= max(limits):
            return names, None, size, False
        target = tuple(max(1, round(k * max(limits) / max(size))) for k in size)
        data = (folder / name).read_bytes()
        check(sha(data) == digest, "Source changed while reading " + name)
        out, hit = resize(data, digest, target, not args.no_cache and not args.dry_run)
        return names, out, target, hit

    aliases, after, updates = {}, {}, {}
    hits = revised = 0
    with ThreadPoolExecutor(max_workers=args.jobs) as pool:
        for names, blob, size, hit in pool.map(process, groups.items()):
            first = next((n for n in names if roles[n].model and n in disk), None)
            hits += hit
            if blob is not None:
                revised += 1
            result = (sha(blob), size, len(blob)) if blob is not None else before[names[0]]
            for n in names:
                after[n] = result
                if args.aliases and roles[n].model and n != first:
                    check(first and before[n][0] == before[first][0], "Inconsistent texture alias")
                    aliases[n] = first
                elif blob is not None:
                    updates[n] = blob
                if roles[n].limit == 0:
                    check(before[n] == after[n], "Protected map changed " + n)
            if args.verbose:
                print(f"{names[0]:26} {before[names[0]][1]} -> {size}  x{len(names)}")

    plan = {n: spec for n, spec in after.items() if n not in aliases}
    check(all(n in plan for n in aliases.values()), "Alias points to another alias")
    text = "".join(f"{n}\t{aliases[n]}\n" for n in sorted(aliases)).encode("ascii")
    if not args.dry_run:
        # All conversions and validations finish before touching the private
        # copy. Each write is a replacement, including for hard-linked copies.
        for name, spec in disk.items():
            p = folder / name
            ordinary(p)
            check(sha(p.read_bytes()) == spec[0], f"File changed before commit {p}")
            meta = folder / (name + ".meta")
            if name in aliases and os.path.lexists(meta):
                ordinary(meta)
        for name, blob in updates.items():
            atomic(folder / name, blob)
        manifest = folder / ALIAS_FILE
        if args.aliases and (text or manifest.exists()):
            if not manifest.exists() or manifest.read_bytes() != text:
                atomic(manifest, text)
            for name in sorted(aliases.keys() & disk.keys()):
                (folder / name).unlink()
                (folder / (name + ".meta")).unlink(missing_ok=True)
        elif manifest.exists() and not old_aliases:
            manifest.unlink()
        for name, spec in plan.items():
            check(sha((folder / name).read_bytes()) == spec[0], "Validation failed " + name)
        check({p.name for p in folder.glob("*.png")} == set(plan), "Unexpected PNG after processing")
    print("Preview only." if args.dry_run else "Prepared Android copy.", folder)
    print(f"PNG files {len(disk)} -> {len(plan)}, {len(aliases)} aliases, {revised} unique resizes, {hits} cache hits.")
    print(f"PNG disk {sum(v[2] for v in disk.values())/MIB:.2f} -> "
          f"{(sum(v[2] for v in plan.values())+len(text))/MIB:.2f} MiB (before APK compression).")
    startup = {n for n, r in roles.items() if r.model in HOME or r.family in {"faces", "markings", "coast"}}
    takeoff = startup | {n for n, r in roles.items() if r.model in CARRIERS}
    print("Estimated PNG-only GPU memory in MiB with full RGBA32 mip chains, shared maps counted once")
    for label, names in [("All assets", roles), ("Intro + home models", startup), ("Plus 12 carriers", takeoff)]:
        print(f"  {label:<22} {budget(roles,before,names):7.2f} -> {budget(roles,after,names):7.2f}")
    for family in sorted({r.family for r in roles.values()}):
        keys = [k for k, r in roles.items() if r.family == family]
        print(f"    {family:<20} {budget(roles,before,keys):7.2f} -> {budget(roles,after,keys):7.2f}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--assets", type=Path, required=True, help="The disposable Android .../Player/Assets")
    parser.add_argument("--aliases", action="store_true", help="Requires Cargo support for MobileAliases.txt")
    parser.add_argument("--no-cache", action="store_true", help="Bypass the local build cache")
    parser.add_argument("--dry-run", action="store_true", help="Convert and estimate in memory only")
    parser.add_argument("--verbose", action="store_true")
    parser.add_argument("--jobs", type=int, default=3, choices=range(1, 9))
    args = parser.parse_args()
    try:
        run(args)
    except (OSError, KeyError, ValueError, TypeError) as exc:
        print(f"Mobile asset pass failed: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
