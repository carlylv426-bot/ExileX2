"""Writes data/poe2/mtx-looks.json: what each worn cosmetic draws (PORTING-POE2.md, wave 94).

    python scripts/re/poe2/mtx_looks.py [Bundles2 folder]

The worn table (S->C 0x226) only marks a cosmetic worn; the model draws what the player object's Inventories
component carries (InstanceEquipmentPoe2.Worn). Each Inventories record has two cosmetic references before its own
art: (u16 ItemVisualIdentity HASH16, u32 MTXTypeGameSpecific HASH32, u8) read by 0x1426d6520 into +0x18 (a skin, an
attachment, a character effect) and (u16 ItemVisualEffect HASH16, u32 HASH32, u8) read by 0x1426d66f0 into +0x40 (a
weapon effect); both look the HASH32 up in Data/Balance/MTXTypeGameSpecific.dat (string 0x142f92860).

Written from the game data:
- "slots": each MicrotransactionSlot row: {"id", "name", "model": the visual slot it dresses (column _7, the
  Inventories visual slot: Weapon1 0 ... Amulet1 17, cosmetic-only 7 back, 18 character effect, 19 footprints,
  20/21 helmet attachments, 22 hip, 26 character skin; 31 = none, written null), "group": column _11 (what
  ItemisedVisualEffect _8 names), "weaponEffect": the slot's kind is a weapon effect (group 2)}.
- "looks": per MtxTypes HASH32 with an ItemisedVisualEffect or Pet row: {"hash", "visual": ItemVisualIdentity HASH16
  (0 none), "effect": ItemVisualEffect HASH16 (0 none), "groups": its slot groups, "stats": [[Stats row + 1, value]]
  (the client's stat keys), and for a pet "pet": {"row": Pet row, "type": its object type, "components": the
  components the client deserializes (.ot chain, Positioned first, parents first), "model": Animated's
  animated_object, "sharedStates": StateMachine's shared states}}, and "unsupported": true for one still in PoE1's shape
  (unconverted, below).

Files come from the Steam bundles through scripts/re/poe2/steamdump and are cached in Tools/re/out/poe2.
"""
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
sys.path.insert(0, HERE)
BUNDLES = sys.argv[1] if len(sys.argv) > 1 else None
if BUNDLES:
    os.environ["POE2_BUNDLES"] = BUNDLES
sys.argv = sys.argv[:1] + ([BUNDLES] if BUNDLES else [])
import dat  # noqa: E402
import ot_components  # noqa: E402
import monster_varieties  # noqa: E402  (fetch and load of .ot chains from the Steam bundles)

OUT = os.path.join(dat.REPO, "data", "poe2", "mtx-looks.json")
NO_SLOT = 31
WEAPON_EFFECT_GROUP = 2


def hash16s(name):
    return [r.get("HASH16") or 0 for r in dat.table(name)]


# ItemVisualIdentity's model files per body (Str, Dex, Int, StrDex, StrInt, DexInt): PoE2's columns, else PoE1's.
BODIES = (("_48", "MarauderSMFiles"), ("_49", "RangerSMFiles"), ("_50", "WitchSMFiles"), ("_51", "DuelistDexSMFiles"),
          ("_52", "TemplarSMFiles"), ("_53", "ShadowSMFiles"))
EXTRA_BODIES = ("_69", "_70", "_71", "_72", "_73", "_74")
WEAPON_SKIN_GROUP = 1
ARMOR_GROUPS = frozenset({4, 6, 8, 9, 29})
ITEM_REPLACING_GROUPS = frozenset({1, 2, 4, 6, 8, 9, 19, 20, 22})
UI_IMAGES = "Art/UIImages1.txt"
FRAME_SPRITE_PREFIX = "Art/2DArt/UIImages/Common/MTX/SupporterIconFrame"
PORTRAIT_SPRITE_PREFIX = "Art/2DArt/UIImages/Common/PortraitVariations/"
OLD_FXGRAPH_RE = re.compile(r"(?:FlipbookOld|RotateUVOld|FadeByTimeOld)\.fxgraph", re.I)
ASSET_REF_RE = re.compile(r'((?:Metadata|Art)/[^"\'\s\r\n]+\.(?:ao|smd|sm|mat|dds|epk|pet|trl|fxgraph))', re.I)
TEXT_ASSET_EXTS = (".ao", ".sm", ".mat", ".epk", ".pet", ".trl")


def is_dev_placeholder(name):
    """True for unreleased / internal developer entries ([DNT], DO NOT USE)."""
    up = (name or "").upper()
    return "[DNT]" in up or "DO NOT USE" in up


def _dds_missing(paths):
    """Return the subset of .dds paths absent from Bundles2 (checking tiny .dds.header first, then .dds fallback)."""
    todo = sorted({p for p in paths if p.lower().endswith(".dds")})
    if not todo:
        return set()
    dat.fetch([p + ".header" for p in todo])
    no_hdr = [p for p in todo if not os.path.exists(dat.cached(p + ".header"))]
    if no_hdr:
        dat.fetch(no_hdr)
    return {p.lower() for p in no_hdr if not os.path.exists(dat.cached(p))}


def broken_asset_chains(roots_by_key, max_hops=4):
    """Given {key: [root asset paths]}, walk .ao/.sm/.mat/.epk/.pet/.trl chains and return keys that have missing
    referenced assets (.ao/.sm/.smd/.mat/.dds/.epk/.pet) or removed PoE1 shaders (FlipbookOld/RotateUVOld/FadeByTimeOld)."""
    initial = sorted({p for ps in roots_by_key.values() for p in ps if p})
    if not initial:
        return set()
    dat.fetch(initial)
    fetched = {p.lower() for p in initial}
    queue = [p for p in initial if os.path.exists(dat.cached(p)) and p.lower().endswith(TEXT_ASSET_EXTS)]
    edges = {}
    bad_fx_files = set()
    all_dds = set()
    all_other = set()

    for _ in range(max_hops):
        nxt = []
        for p in queue:
            pl = p.lower()
            if pl in edges:
                continue
            t = text(p)
            if pl.endswith(".mat") and OLD_FXGRAPH_RE.search(t):
                bad_fx_files.add(pl)
            refs = []
            for ref in ASSET_REF_RE.findall(t):
                ref = ref.replace("\\", "/")
                refs.append(ref)
                rl = ref.lower()
                if rl.endswith(".dds"):
                    all_dds.add(ref)
                elif rl.endswith(".fxgraph"):
                    if OLD_FXGRAPH_RE.search(ref):
                        bad_fx_files.add(pl)
                elif rl.endswith(TEXT_ASSET_EXTS):
                    if rl not in fetched:
                        fetched.add(rl)
                        nxt.append(ref)
                else:
                    all_other.add(ref)
            for ext in re.findall(r'^\s*extends\s+"([^"]+)"', t, re.M):
                if ext != "nothing":
                    ep = ext if ext.endswith(".ao") else ext + ".ao"
                    refs.append(ep)
                    if ep.lower() not in fetched:
                        fetched.add(ep.lower())
                        nxt.append(ep)
            edges[pl] = refs
        if not nxt:
            break
        dat.fetch(sorted(nxt))
        queue = [p for p in nxt if os.path.exists(dat.cached(p))]

    missing_dds = _dds_missing(all_dds)
    other_list = sorted(all_other)
    if other_list:
        dat.fetch(other_list)

    broken = set()
    for key, roots in roots_by_key.items():
        if not roots:
            continue
        seen = set()
        stack = list(roots)
        is_bad = False
        while stack and not is_bad:
            cur = stack.pop()
            cl = cur.lower()
            if cl in seen:
                continue
            seen.add(cl)
            if cl.endswith(".dds"):
                if cl in missing_dds:
                    is_bad = True
                continue
            if cl.endswith(".fxgraph"):
                if OLD_FXGRAPH_RE.search(cur):
                    is_bad = True
                continue
            if not os.path.exists(dat.cached(cur)):
                is_bad = True
                continue
            if cl in bad_fx_files:
                is_bad = True
                continue
            for ref in edges.get(cl, ()):
                if ref.lower() not in seen:
                    stack.append(ref)
        if is_bad:
            broken.add(key)
    return broken


def text(path):
    if not os.path.exists(dat.cached(path)):
        return ""
    with open(dat.cached(path), "rb") as f:
        b = f.read()
    return b.decode("utf-16" if b[:2] == b"\xff\xfe" else "utf-16le" if b[1:2] == b"\0" else "utf-8", errors="replace")


def _ao_skins(paths):
    """Fetch .ao files recursively along `extends "..."` chains and return {path: [skin .sm paths]}."""
    seen = set()
    queue = sorted(p for p in paths if p.endswith(".ao"))
    while queue:
        dat.fetch(queue)
        nxt = set()
        for p in queue:
            seen.add(p)
            for ext in re.findall(r'^\s*extends\s+"([^"]+)"', text(p), re.M):
                ep = ext if ext.endswith(".ao") else ext + ".ao"
                if ep not in seen:
                    nxt.add(ep)
        queue = sorted(nxt)

    cache = {}

    def resolve(p, depth=0):
        if depth > 10:
            return []
        if p in cache:
            return cache[p]
        if p.endswith(".sm"):
            cache[p] = [p]
            return [p]
        if not p.endswith(".ao"):
            cache[p] = []
            return []
        t = text(p)
        found = re.findall(r'^\s*skin\s*=\s*"([^"]+\.sm)"', t, re.M)
        for ext in re.findall(r'^\s*extends\s+"([^"]+)"', t, re.M):
            ep = ext if ext.endswith(".ao") else ext + ".ao"
            found.extend(resolve(ep, depth + 1))
        cache[p] = found
        return found

    return {p: resolve(p) for p in paths}


def unconverted(visuals):
    """Of {hash: ItemVisualIdentity row}, those whose models are fitted to PoE1's bodies: every populated body's mesh
    (.ao [following extends] -> .sm -> .smd) is a "DOLm" version 2. Every mesh fitted to PoE2's bodies is version 5 or
    later: no version 2 one hides PoE2's body parts (hide_parent_segments), and none is in a bundle PoE2's shop sells
    (2026-12-25)."""
    files = {}
    for h, v in visuals.items():
        bodies = [v.get(a) or v.get(b) or [] for a, b in BODIES]
        extra = [v.get(c) or [] for c in EXTRA_BODIES if v.get(c)]
        if any(bodies) or extra:
            files[h] = bodies + extra
    paths = {p for bodies in files.values() for f in bodies for p in f}
    skins = _ao_skins(paths)
    dat.fetch(sorted({s for ss in skins.values() for s in ss}))
    meshes = {s: re.findall(r'SkinnedMeshData "([^"]+)"', text(s)) for ss in skins.values() for s in ss}
    dat.fetch(sorted({m for ms in meshes.values() for m in ms}))

    def old(mesh):
        if not os.path.exists(dat.cached(mesh)):
            return False
        with open(dat.cached(mesh), "rb") as f:
            head = f.read(64)
        at = head.find(b"DOLm")
        return at >= 0 and head[at + 4] == 2

    mats = {s: re.findall(r'"([^"]+\.mat)"', text(s), re.I) for ss in skins.values() for s in ss}
    all_mats = sorted({mp for mps in mats.values() for mp in mps})
    if all_mats:
        dat.fetch(all_mats)
    old_shader_mats = {mp for mp in all_mats if OLD_FXGRAPH_RE.search(text(mp))}

    return {h for h, bodies in files.items()
            if all(any(old(m) for p in f for s in skins[p] for m in meshes[s]) for f in bodies if f)
            or any(mp in old_shader_mats for f in bodies for p in f for s in skins[p] for mp in mats[s])}


def ui_sprites():
    """All quoted sprite names listed in Art/UIImages1.txt."""
    dat.fetch([UI_IMAGES])
    return {m.group(1) for line in text(UI_IMAGES).splitlines()
            if (m := re.match(r'^"([^"]+)"\s+"([^"]+)"', line))}


def main():
    specific_rows = dat.table("MtxTypeGameSpecific")
    specific = [r["HASH32"] for r in specific_rows]
    specific_by_hash = {r["HASH32"]: r for r in specific_rows}
    mtx_by_hash = {r["HASH32"]: r for r in dat.table("MtxTypes") if r["HASH32"] in specific_by_hash}
    shop = set(mtx_by_hash)
    visual_rows = dat.table("ItemVisualIdentity")
    identities = [r.get("HASH16") or 0 for r in visual_rows]
    non_poe2_worn = {}
    non_poe2_weapon_skins = {}
    non_poe2_weapon_effects = {}
    eff_rows = dat.table("ItemVisualEffect")
    effects = [r.get("HASH16") or 0 for r in eff_rows]

    slots = [{"id": r["Id"], "name": r["SlotName"] or r["Name"] or "", "model": None if r["_7"] in (None, NO_SLOT) else r["_7"],
              "group": r["_11"], "weaponEffect": r["_11"] == WEAPON_EFFECT_GROUP}
             for r in dat.table("MicrotransactionSlot")]

    looks = {}
    armor_unsupported = 0
    for r in dat.table("ItemisedVisualEffect"):
        if r["Mtx"] is None or r["Mtx"] >= len(specific) or specific[r["Mtx"]] not in shop:
            continue
        h = specific[r["Mtx"]]
        if h in looks:  # the first row of a cosmetic wins, as the Gateway's CosmeticEffects
            continue
        stats = [[s + 1, v] for s, v in zip(r["Stats"] or [], r["_7"] or [])]
        groups = r["_8"] or []
        entry = {"hash": h,
                 "visual": identities[r["VisualIdentity"]] if r["VisualIdentity"] is not None else 0,
                 "effect": effects[r["VisualEffect"]] if r["VisualEffect"] is not None else 0,
                 "groups": groups, "stats": stats}
        if r.get("Character"):
            entry["characters"] = list(r["Character"])
        if r.get("ItemClasses") and (set(groups) & ITEM_REPLACING_GROUPS):
            entry["itemClasses"] = sorted({c + 1 for c in r["ItemClasses"]})
        looks[h] = entry
        poe2_native = bool(mtx_by_hash[h].get("_20"))
        if set(groups) & ARMOR_GROUPS:
            # Never show or draw armor/character-skin cosmetics that are not natively supported for PoE2 (MtxTypes._20 == False):
            # their models are PoE1-fitted, partially converted, or missing meshes and clash with PoE2 character bodies.
            if not poe2_native:
                entry["unsupported"] = True
                armor_unsupported += 1
        elif not poe2_native:
            if r["VisualIdentity"] is not None:
                vrow = visual_rows[r["VisualIdentity"]]
                if WEAPON_SKIN_GROUP in groups:
                    wpaths = [x for val in vrow.values() for x in (val if isinstance(val, list) else [val])
                              if isinstance(x, str) and x.endswith((".ao", ".sm"))]
                    if wpaths:
                        non_poe2_weapon_skins[h] = wpaths
                else:
                    non_poe2_worn[h] = vrow
            if r["VisualEffect"] is not None and WEAPON_EFFECT_GROUP in groups:
                erow = eff_rows[r["VisualEffect"]]
                epaths = [v for v in erow.values() if isinstance(v, str) and v.endswith((".epk", ".pet", ".ao"))]
                if epaths:
                    non_poe2_weapon_effects[h] = epaths

    unconverted_other = unconverted(non_poe2_worn)
    broken_weapons = broken_asset_chains(non_poe2_weapon_skins, max_hops=3) | broken_asset_chains(non_poe2_weapon_effects, max_hops=3)
    for h in unconverted_other | broken_weapons:
        looks[h]["unsupported"] = True

    sprites = ui_sprites()

    # Portrait border frames (MicrotransactionSocialFrameVariations, slot 17): keyed by Id (1..426), not row index.
    # Mark any frame whose SupporterIconFrame{Id} sprite and optional BK2 video are absent from the bundles unsupported.
    sf_rows = dat.table("MicrotransactionSocialFrameVariations")
    bk2_paths = sorted({r["BK2File"] for r in sf_rows if r.get("BK2File")})
    if bk2_paths:
        dat.fetch(bk2_paths)
    frames_count, frames_unsupported = 0, 0
    for r in sf_rows:
        idx = r.get("MtxTypeGameSpecific")
        if idx is None or idx >= len(specific) or specific[idx] not in shop:
            continue
        h = specific[idx]
        fid = r["Id"]
        look = looks.setdefault(h, {"hash": h, "visual": 0, "effect": 0, "groups": [], "stats": []})
        look["socialFrame"] = fid
        frames_count += 1
        has_sprite = f"{FRAME_SPRITE_PREFIX}{fid}" in sprites
        has_bk2 = bool(r.get("BK2File")) and os.path.exists(dat.cached(r["BK2File"]))
        if not has_sprite and not has_bk2:
            look["unsupported"] = True
            frames_unsupported += 1

    # Character portraits (MicrotransactionCharacterPortraitVariations, slot 16): keyed by _1 (1..9).
    portraits_count = 0
    for r in dat.table("MicrotransactionCharacterPortraitVariations"):
        idx = r.get("MtxTypeGameSpecific")
        if idx is None or idx >= len(specific) or specific[idx] not in shop:
            continue
        h = specific[idx]
        pid = r["_1"]
        look = looks.setdefault(h, {"hash": h, "visual": 0, "effect": 0, "groups": [], "stats": []})
        look["portrait"] = pid
        portraits_count += 1
        if f"{PORTRAIT_SPRITE_PREFIX}{pid}" not in sprites:
            look["unsupported"] = True

    # Portals (MicrotransactionPortalVariations, slot 20): keyed by Id (1..320), not row index.
    # Keep all PoE2-native portals (except internal Hideout BuiltInMapPortal props) AND all classic/regional/console
    # portals whose full .ao/.sm/.mat/.dds/.epk/.pet chain is present and free of removed PoE1 shaders
    # (FlipbookOld / RotateUVOld / FadeByTimeOld). Export portalAo so PortalObjectPoe2 spawns directly on frame 0.
    pv_rows = dat.table("MicrotransactionPortalVariations")
    portal_aos = sorted({p for r in pv_rows for p in (r.get("AOFile"), r.get("MapAOFile")) if p})
    if portal_aos:
        dat.fetch(portal_aos)
    non_poe2_portal_roots = {}
    for r in pv_rows:
        idx = r.get("MtxTypeGameSpecific")
        if idx is None or idx >= len(specific) or specific[idx] not in shop:
            continue
        h = specific[idx]
        ao = r.get("AOFile") or r.get("MapAOFile") or ""
        if not mtx_by_hash[h].get("_20") and ao and os.path.exists(dat.cached(ao)):
            non_poe2_portal_roots[h] = [ao]
    broken_portals = broken_asset_chains(non_poe2_portal_roots, max_hops=4)
    portals_count, portals_unsupported = 0, 0
    for r in pv_rows:
        idx = r.get("MtxTypeGameSpecific")
        if idx is None or idx >= len(specific) or specific[idx] not in shop:
            continue
        h = specific[idx]
        pid = r["Id"]
        look = looks.setdefault(h, {"hash": h, "visual": 0, "effect": 0, "groups": [], "stats": []})
        look["portal"] = pid
        portals_count += 1
        hideout_builtin = (mtx_by_hash[h].get("Id") or "").startswith("Metadata/Items/Hideout/")
        ao = r.get("AOFile") or r.get("MapAOFile") or ""
        ao_ok = bool(ao) and os.path.exists(dat.cached(ao))
        if hideout_builtin or not ao_ok or h in broken_portals or is_dev_placeholder(mtx_by_hash[h].get("Name")):
            look["unsupported"] = True
            portals_unsupported += 1
        else:
            look["portalAo"] = ao

    # Cursors (slot 23) and Merchant Page Tab (slot 61): record their entries so slot rules apply to them too.
    for table_name, col in (("MicrotransactionCursorVariations", "MtxTypeGameSpecific"),
                            ("MicrotransactionMerchantStashVariations", "_0")):
        for r in dat.table(table_name):
            idx = r.get(col)
            if idx is None or idx >= len(specific) or specific[idx] not in shop:
                continue
            h = specific[idx]
            looks.setdefault(h, {"hash": h, "visual": 0, "effect": 0, "groups": [], "stats": []})

    pets = [(i, r) for i, r in enumerate(dat.table("Pet"))
            if r["MtxTypeGameSpecific"] is not None and r["MtxTypeGameSpecific"] < len(specific)
            and specific[r["MtxTypeGameSpecific"]] in shop]
    files = monster_varieties.load([r["Id"] for _, r in pets])
    skipped = 0
    non_poe2_pet_roots = {}
    for i, r in pets:
        h = specific[r["MtxTypeGameSpecific"]]
        m = ot_components.merge(r["Id"], files, {})
        look = looks.setdefault(h, {"hash": h, "visual": 0, "effect": 0, "groups": [], "stats": []})
        if m["missing"]:
            skipped += 1
            look["unsupported"] = True
            print(f"{r['Id']}: .ot missing for {', '.join(m['missing'])}", file=sys.stderr)
            continue
        look["pet"] = {"row": i, "type": r["Id"], "components": m["components"][:m["read"]],
                       "model": m["animated_object"], "sharedStates": m["shared_states"],
                       "sharedTimers": len(m["shared_timers"] or [])}
        if not mtx_by_hash[h].get("_20") and m["animated_object"]:
            non_poe2_pet_roots[h] = [m["animated_object"]]
    broken_pets = broken_asset_chains(non_poe2_pet_roots, max_hops=3)
    for h in broken_pets:
        looks[h]["unsupported"] = True

    # Exact allowed MicrotransactionSlot Ids from MtxTypeGameSpecific._6 (handles frames, portraits, portals, pets, cursors, etc.),
    # and mark any internal developer placeholder ([DNT] / DO NOT USE) unsupported across all slots.
    dnt_unsupported = 0
    for h, look in looks.items():
        allowed = specific_by_hash[h].get("_6") or []
        if allowed:
            look["slots"] = list(allowed)
        if not look.get("unsupported") and is_dev_placeholder(mtx_by_hash[h].get("Name")):
            look["unsupported"] = True
            dnt_unsupported += 1

    rows = sorted(looks.values(), key=lambda x: x["hash"])
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8") as f:
        f.write('{"slots": [\n' + ",\n".join(" " + json.dumps(s, separators=(",", ":")) for s in slots) + "\n],\n")
        f.write('"looks": [\n' + ",\n".join(" " + json.dumps(r, separators=(",", ":")) for r in rows) + "\n]}\n")
    with_pet = sum(1 for r in rows if "pet" in r)
    total_unsupported = sum(1 for r in rows if r.get("unsupported"))
    print(f"{len(slots)} slots, {len(rows)} looks ({with_pet} pets, {skipped} pets without .ot, "
          f"{frames_count} frames/{frames_unsupported} unsupported, {portraits_count} portraits, "
          f"{portals_count} portals/{portals_unsupported} unsupported, "
          f"{armor_unsupported} non-PoE2 armors/character-skins, {len(unconverted_other)} other unconverted, "
          f"{dnt_unsupported} dev placeholders, {total_unsupported} unsupported total) -> {OUT}", file=sys.stderr)


if __name__ == "__main__":
    main()
