using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace GameServer.Core.World;

/// <summary>
/// What each worn cosmetic draws (PORTING-POE2.md, wave 94), from data/poe2/mtx-looks.json
/// (scripts/re/poe2/mtx_looks.py). The worn table (Sâ†’C 0x226) only marks a cosmetic worn; the model draws what the
/// player's Inventories records carry. Each record (0x1426d6940) has two cosmetic references before its own art: a skin
/// (u16 ItemVisualIdentity HASH16, u32 MTXTypeGameSpecific HASH32, u8; 0x1426d6520 â†’ +0x18) and a weapon effect (u16
/// ItemVisualEffect HASH16, u32 HASH32, u8; 0x1426d66f0 â†’ +0x40); both resolve the HASH32 in
/// Data/Balance/MTXTypeGameSpecific.dat (0x142f92860). The character screen's records (0x1426c41a0) are the same.
/// <list type="bullet">
/// <item>A MicrotransactionSlot's column _7 is the visual slot it dresses: an item's (Weapon1 0 â€¦ Amulet1 17, as
/// Inventories row byte 23) or one only cosmetics fill (<see cref="CosmeticOnlySlots"/>: 7 back attachment, 18
/// character effect, 19 footprints, 20 and 21 helmet attachments, 22 hip, 26 character skin); 31 is none (pets,
/// portals, the HUD â€¦). Column _11 is the slot's group, which ItemisedVisualEffect _8 lists for each cosmetic.</item>
/// <item>A skin or an attachment is ItemisedVisualEffect's VisualIdentity, a weapon effect its VisualEffect; Stats
/// with the values of column _7 are stats it gives the character (footprints footstep_effect_variation, apparitions
/// imp_variation â€¦).</item>
/// <item>A pet is a Pet row (its MtxTypeGameSpecific row): an object of its own (<see cref="PetObjectPoe2"/>).</item>
/// </list>
/// </summary>
public sealed class Poe2CosmeticLooks
{
    public const string DefaultPath = "data/poe2/mtx-looks.json";

    /// <summary>Whether worn cosmetics are drawn (env <c>Game_POE2_MTX_DRAW</c>, on by default; set to <c>0</c> to turn
    /// off model, preview, frame, portrait, portal and pet cosmetic drawing).</summary>
    public static bool Enabled { get; set; } = Environment.GetEnvironmentVariable("Game_POE2_MTX_DRAW") != "0";

    /// <summary>The visual slots only cosmetics fill (MicrotransactionSlot _7 values no Inventories row has).</summary>
    public static readonly IReadOnlySet<byte> CosmeticOnlySlots = new HashSet<byte> { 7, 18, 19, 20, 21, 22, 26 };

    /// <summary>The Cosmetics tab slots whose pick is one skill's (Skill Gem Effect): its stats are not the character's.</summary>
    public const byte SkillGemEffectSlot = 55;

    /// <summary>Special MicrotransactionSlot Ids handled beyond item visual records.</summary>
    public const byte PortraitSlot = 16, SocialFrameSlot = 17, PetSlot1 = 18, PetSlot2 = 19, PortalSlot = 20,
        CursorSlot = 23, MerchantPageTabSlot = 61;

    /// <summary>MicrotransactionSlotAdditionalDefaultOptions values for <see cref="PortalSlot"/> (slot 20 with recordId 0):
    /// 1 = one random portal for every portal, 2 = random per portal, 3 = one random favourite, 4 = random favourite per portal.</summary>
    public const byte RandomPortalOne = 1, RandomPortalEach = 2, RandomFavouritePortalOne = 3, RandomFavouritePortalEach = 4;

    public static bool IsRandomPortalOption(byte option) => option is >= RandomPortalOne and <= RandomFavouritePortalEach;
    public static bool IsStickyRandomPortalOption(byte option) => option is RandomPortalOne or RandomFavouritePortalOne;

    /// <summary>A Cosmetics tab slot: its MicrotransactionSlot Id, name, the visual slot it dresses (null: none), its
    /// group (column _11) and whether it holds a weapon effect (group 2: the record's second reference).</summary>
    public sealed record Slot(byte Id, string Name, byte? Model, int Group, bool WeaponEffect);

    /// <summary>A pet's object type: its Pet row, the type path, the components the client deserializes (Positioned
    /// first, the .ot chain parents first), Animated's .ao and StateMachine's shared states with their defaults.</summary>
    public sealed record PetType(int Row, string Type, IReadOnlyList<string> Components, string? Model,
        IReadOnlyList<(string Name, int Default)> SharedStates, int SharedTimers = 0);

    /// <summary>One cosmetic's look (by its MtxTypes / MTXTypeGameSpecific HASH32): ItemVisualIdentity and
    /// ItemVisualEffect HASH16s (0 for none), the slot groups it fits, its stats (client keys = Stats row + 1), pet type,
    /// unsupported flag (non-PoE2 armor, PoE1-fitted wearable, missing sprite/AO/.ot), portrait border frame Id (1–426),
    /// character portrait Id (1–9), portal variation Id (1–320), exact allowed MicrotransactionSlot Ids, allowed character
    /// class rows (for class-restricted sets such as Zodiac Dragon / Erlang Shen / Chang'e), and allowed item class types
    /// (<c>ItemClasses row + 1</c>, matching <see cref="VisibleItem.Type"/>).</summary>
    public sealed record Look(uint Hash, ushort Visual, ushort Effect, IReadOnlyList<int> Groups,
        IReadOnlyList<(uint Key, int Value)> Stats, PetType? Pet = null, bool Unsupported = false,
        ushort SocialFrame = 0, ushort Portrait = 0, ushort Portal = 0,
        IReadOnlyList<byte>? Slots = null, IReadOnlyList<byte>? Characters = null, IReadOnlyList<byte>? ItemClasses = null,
        string? PortalAo = null);

    readonly Dictionary<byte, Slot> _slots;
    readonly Dictionary<uint, Look> _looks;
    readonly Dictionary<ushort, string> _portalAos;

    public Poe2CosmeticLooks(IEnumerable<Slot> slots, IEnumerable<Look> looks)
    {
        _slots = [];
        foreach (var s in slots) _slots.TryAdd(s.Id, s);
        _looks = [];
        _portalAos = [];
        foreach (var l in looks)
        {
            _looks.TryAdd(l.Hash, l);
            if (!l.Unsupported && l.Portal != 0 && !string.IsNullOrEmpty(l.PortalAo))
                _portalAos.TryAdd(l.Portal, l.PortalAo);
        }
    }

    public static readonly Poe2CosmeticLooks Empty = new([], []);

    public int Count => _looks.Count;

    public Slot? SlotOf(byte id) => _slots.GetValueOrDefault(id);

    public Look? Of(uint hash) => _looks.GetValueOrDefault(hash);

    /// <summary>The object types of the pets.</summary>
    public IEnumerable<PetType> PetTypes => _looks.Values.Select(l => l.Pet).OfType<PetType>();

    static readonly Lazy<Poe2CosmeticLooks> Loaded = new(() => Load());

    /// <summary>The table in <see cref="DefaultPath"/>, loaded on first use.</summary>
    public static Poe2CosmeticLooks Current => Loaded.Value;

    // Prefer exact allowed MicrotransactionSlot Ids (MtxTypeGameSpecific._6) when present; else fall back to special-table
    // slot bindings (Pet, SocialFrame, Portrait, Portal) and group matching.
    private static bool Fits(Slot slot, Look look)
    {
        if (look.Slots is { Count: > 0 } allowed) return allowed.Contains(slot.Id);
        if (look.Pet is not null) return slot.Id is PetSlot1 or PetSlot2;
        if (look.SocialFrame != 0) return slot.Id == SocialFrameSlot;
        if (look.Portrait != 0) return slot.Id == PortraitSlot;
        if (look.Portal != 0) return slot.Id == PortalSlot;
        return look.Groups.Count == 0 || slot.Group < 0 || look.Groups.Contains(slot.Group);
    }

    private static bool FitsClass(Look look, byte? classRow) =>
        classRow is null || look.Characters is not { Count: > 0 } allowed || allowed.Contains((byte)(classRow.Value & 0x1f));

    public bool CanWear(byte slot, uint hash, byte? classRow = null) =>
        SlotOf(slot) is not { } s || Of(hash) is not { } l || (Fits(s, l) && FitsClass(l, classRow));

    /// <summary>Whether <paramref name="hash"/> is supported for PoE2 overall but restricted to other character classes.</summary>
    public bool IsWrongClass(uint hash, byte? classRow) =>
        classRow is not null && Of(hash) is { Unsupported: false } l && !FitsClass(l, classRow);

    /// <summary>The known look and slot of a wearable cosmetic, else null.</summary>
    public (Slot Slot, Look Look)? Worn(byte slot, uint hash, byte? classRow = null) =>
        SlotOf(slot) is { } s && Of(hash) is { Unsupported: false } l && Fits(s, l) && FitsClass(l, classRow) ? (s, l) : null;

    /// <summary>
    /// The model's records dressed in the worn cosmetics (MicrotransactionSlot Id → MtxTypes HASH32): a skin or
    /// attachment in the first reference of the item record in its visual slot, a weapon effect in the second (taking
    /// precedence over a weapon skin's own visual effect); a cosmetic-only visual slot gets a record of its own (including
    /// effect-only footprints in visual slot 19). A skin needs a compatible item in its slot: a slot whose record is
    /// missing, empty or of an incompatible item class is left alone. With <paramref name="emptied"/>, a record that takes
    /// each of those cosmetic-only slots off the model is added.
    /// </summary>
    public IReadOnlyList<VisibleItem> Dress(IReadOnlyList<VisibleItem> looks, IEnumerable<(byte Slot, uint Hash)> worn,
        IEnumerable<byte>? emptied = null, byte? classRow = null)
    {
        var dressed = looks.ToList();
        var own = new SortedDictionary<byte, VisibleItem>();
        var active = new List<(Slot Slot, Look Look, uint Hash)>();
        foreach (var (id, hash) in worn)
            if (Worn(id, hash, classRow) is ({ } slot, { } look) && slot.Model is not null) active.Add((slot, look, hash));

        // First pass: skins and cosmetic-only attachments/footprints; second pass: dedicated weapon effects (so a worn
        // weapon effect always overrides a weapon skin's built-in VisualEffect).
        foreach (var (slot, look, hash) in active.Where(a => !a.Slot.WeaponEffect))
        {
            byte model = slot.Model!.Value;
            if (CosmeticOnlySlots.Contains(model))
            {
                if (look.Visual != 0 || look.Effect != 0)
                    own[model] = new VisibleItem(model, look.Visual)
                    {
                        SkinVisual = look.Visual, SkinHash = look.Visual != 0 ? hash : 0u,
                        EffectVisual = look.Effect, EffectHash = look.Effect != 0 ? hash : 0u,
                    };
                continue;
            }
            int at = dressed.FindIndex(v => v.Slot == model);
            if (at < 0 || dressed[at] is not { VisualIdentity: not 0, Type: not 0 } item) continue;
            if (look.ItemClasses is { Count: > 0 } classes && !classes.Contains(item.Type)) continue;
            if (look.Visual != 0)
                dressed[at] = item with
                {
                    SkinVisual = look.Visual, SkinHash = hash,
                    EffectVisual = look.Effect != 0 && item.EffectVisual == 0 ? look.Effect : item.EffectVisual,
                    EffectHash = look.Effect != 0 && item.EffectVisual == 0 ? hash : item.EffectHash,
                };
        }
        foreach (var (slot, look, hash) in active.Where(a => a.Slot.WeaponEffect))
        {
            byte model = slot.Model!.Value;
            if (CosmeticOnlySlots.Contains(model) || look.Effect == 0) continue;
            int at = dressed.FindIndex(v => v.Slot == model);
            if (at < 0 || dressed[at] is not { VisualIdentity: not 0, Type: not 0 } item) continue;
            if (look.ItemClasses is { Count: > 0 } classes && !classes.Contains(item.Type)) continue;
            dressed[at] = item with { EffectVisual = look.Effect, EffectHash = hash };
        }
        foreach (byte gone in emptied ?? [])
            if (CosmeticOnlySlots.Contains(gone) && !own.ContainsKey(gone)) own[gone] = VisibleItem.Empty(gone);
        dressed.AddRange(own.Values);
        return dressed;
    }

    /// <summary>The character screen's records (0x15 / 0x11 Data, <see cref="Protocol.Login.CharacterPreviewPoe2"/>, the
    /// same record as the model's) dressed in a saved character's worn cosmetics when <see cref="Enabled"/>; else as
    /// they are. Last, quivers and arrows go to the slots the client gives them (<see cref="Poe2QuiverLooks"/>). The account's ownership is not checked again: a pick is only saved for an owned cosmetic.</summary>
    public static IReadOnlyList<VisibleItem> DressPreview(IReadOnlyList<VisibleItem> preview, IEnumerable<Accounts.SavedCosmeticPoe2>? worn,
        Poe2CosmeticLooks? table = null, Poe2QuiverLooks? quivers = null, byte? classRow = null)
    {
        var pairs = table is null && !Enabled ? [] : (worn ?? []).Select(w => (w.Slot, w.Hash)).ToList();
        return (quivers ?? Poe2QuiverLooks.Current).Place(
            pairs.Count == 0 || preview.Count == 0 ? preview : (table ?? Current).Dress(preview, pairs, classRow: classRow));
    }

    /// <summary>The equipped portrait border frame Id (<c>MicrotransactionSocialFrameVariations.Id</c>, 1–426; 0 for none).</summary>
    public ushort SocialFrame(IEnumerable<(byte Slot, uint Hash)> worn)
    {
        foreach (var (slot, hash) in worn)
            if (slot == SocialFrameSlot && Worn(slot, hash) is (_, { SocialFrame: not 0 } look)) return look.SocialFrame;
        return 0;
    }

    /// <summary>The equipped character portrait Id (<c>MicrotransactionCharacterPortraitVariations._1</c>, 1–9; 0 for default).</summary>
    public ushort Portrait(IEnumerable<(byte Slot, uint Hash)> worn)
    {
        foreach (var (slot, hash) in worn)
            if (slot == PortraitSlot && Worn(slot, hash) is (_, { Portrait: not 0 } look)) return look.Portrait;
        return 0;
    }

    /// <summary>The character screen's portrait border frame and portrait Ids (0x15 <c>U44</c> / <c>U46</c>) when
    /// <see cref="Enabled"/>, else (0, 0).</summary>
    public static (ushort SocialFrame, ushort Portrait) PreviewFrameAndPortrait(IEnumerable<Accounts.SavedCosmeticPoe2>? worn,
        Poe2CosmeticLooks? table = null)
    {
        if (table is null && !Enabled) return (0, 0);
        if (worn is null) return (0, 0);
        var pairs = worn.Select(w => (w.Slot, w.Hash)).ToList();
        if (pairs.Count == 0) return (0, 0);
        var looks = table ?? Current;
        return (looks.SocialFrame(pairs), looks.Portrait(pairs));
    }

    /// <summary>Resolves the <c>MicrotransactionPortalVariations.Id</c> (1–320, 0 for default) for a portal opened with
    /// the given worn slots and owned hashes, supporting both explicit portal picks and the 4 Random Portal modes.</summary>
    public ushort PortalVariation(IEnumerable<(byte Slot, uint Hash, byte Option)> worn, IEnumerable<uint> ownedHashes,
        Random? random = null, ushort stickyRandom = 0)
    {
        foreach (var (slot, hash, option) in worn)
        {
            if (slot != PortalSlot) continue;
            if (hash != 0)
                return Worn(PortalSlot, hash) is (_, { Portal: not 0 } look) ? look.Portal : (ushort)0;
            if (!IsRandomPortalOption(option)) return 0;
            var pool = ownedHashes.Select(Of).Where(l => l is { Unsupported: false, Portal: not 0 })
                .Select(l => l!.Portal).Distinct().Order().ToList();
            if (pool.Count == 0) return 0;
            if (IsStickyRandomPortalOption(option) && stickyRandom != 0 && pool.Contains(stickyRandom)) return stickyRandom;
            return pool[(random ?? ServerRandom.Create()).Next(pool.Count)];
        }
        return 0;
    }

    /// <summary>The <c>MicrotransactionPortalVariations.AOFile</c> for a supported portal variation Id, or null for the
    /// default portal.</summary>
    public string? PortalAo(ushort variation) => variation != 0 ? _portalAos.GetValueOrDefault(variation) : null;

    /// <summary>The cosmetic-only visual slots the worn cosmetics fill (what <see cref="Dress"/> adds a record for).</summary>
    public IReadOnlySet<byte> CosmeticSlotsFilled(IEnumerable<(byte Slot, uint Hash)> worn, byte? classRow = null)
    {
        var filled = new HashSet<byte>();
        foreach (var (id, hash) in worn)
            if (Worn(id, hash, classRow) is ({ } slot, { } look) && slot.Model is byte model && !slot.WeaponEffect
                && (look.Visual != 0 || look.Effect != 0) && CosmeticOnlySlots.Contains(model))
                filled.Add(model);
        return filled;
    }

    /// <summary>The stats the worn cosmetics give the character, summed per key (a Skill Gem Effect's are its skill's,
    /// not the character's: left out).</summary>
    public IReadOnlyList<(uint Key, int Value)> Stats(IEnumerable<(byte Slot, uint Hash)> worn, byte? classRow = null)
    {
        var sums = new SortedDictionary<uint, int>();
        foreach (var (id, hash) in worn)
            if (id != SkillGemEffectSlot && Worn(id, hash, classRow) is (_, { } look))
                foreach (var (key, value) in look.Stats) sums[key] = sums.GetValueOrDefault(key) + value;
        return [.. sums.Select(s => (s.Key, s.Value))];
    }

    /// <summary>The worn pets: (Pet slot, pet type) for each Pet slot that wears one with a known object type.</summary>
    public IReadOnlyList<(byte Slot, PetType Pet)> Pets(IEnumerable<(byte Slot, uint Hash)> worn) =>
        [.. worn.Where(w => w.Slot is PetSlot1 or PetSlot2).OrderBy(w => w.Slot)
            .Select(w => (w.Slot, Look: Of(w.Hash))).Where(p => p.Look is { Unsupported: false, Pet: not null })
            .Select(p => (p.Slot, p.Look!.Pet!))];

    /// <summary>The table in <paramref name="path"/>, or <see cref="Empty"/> without the file.</summary>
    public static Poe2CosmeticLooks Load(string path = DefaultPath)
    {
        if (!File.Exists(path)) return Empty;
        using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
        var root = doc.RootElement;
        var slots = root.TryGetProperty("slots", out var ss) ? ss.EnumerateArray().Select(s => new Slot(
            (byte)s.GetProperty("id").GetInt32(), s.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "",
            s.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.Number ? (byte)m.GetInt32() : null,
            s.TryGetProperty("group", out var g) && g.ValueKind == JsonValueKind.Number ? g.GetInt32() : -1,
            s.TryGetProperty("weaponEffect", out var we) && we.ValueKind == JsonValueKind.True)).ToList() : [];
        var looks = root.TryGetProperty("looks", out var ls) ? ls.EnumerateArray().Select(ReadLook).ToList() : [];
        return new(slots, looks);
    }

    static Look ReadLook(JsonElement l)
    {
        PetType? pet = null;
        if (l.TryGetProperty("pet", out var p) && p.ValueKind == JsonValueKind.Object)
            pet = new PetType(p.GetProperty("row").GetInt32(), p.GetProperty("type").GetString() ?? "",
                [.. p.GetProperty("components").EnumerateArray().Select(c => c.GetString() ?? "")],
                p.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : null,
                p.TryGetProperty("sharedStates", out var st)
                    ? [.. st.EnumerateArray().Select(s => (s[0].GetString() ?? "", s[1].ValueKind == JsonValueKind.Number ? s[1].GetInt32() : 0))]
                    : [],
                p.TryGetProperty("sharedTimers", out var t) && t.ValueKind == JsonValueKind.Number ? t.GetInt32() : 0);
        return new Look(l.GetProperty("hash").GetUInt32(),
            (ushort)(l.TryGetProperty("visual", out var v) ? v.GetInt32() : 0),
            (ushort)(l.TryGetProperty("effect", out var e) ? e.GetInt32() : 0),
            l.TryGetProperty("groups", out var gs) ? [.. gs.EnumerateArray().Select(x => x.GetInt32())] : [],
            l.TryGetProperty("stats", out var sts) ? [.. sts.EnumerateArray().Select(x => ((uint)x[0].GetInt32(), x[1].GetInt32()))] : [],
            pet, l.TryGetProperty("unsupported", out var un) && un.ValueKind == JsonValueKind.True,
            (ushort)(l.TryGetProperty("socialFrame", out var sf) ? sf.GetInt32() : 0),
            (ushort)(l.TryGetProperty("portrait", out var pt) ? pt.GetInt32() : 0),
            (ushort)(l.TryGetProperty("portal", out var pv) ? pv.GetInt32() : 0),
            l.TryGetProperty("slots", out var sl) ? [.. sl.EnumerateArray().Select(x => (byte)x.GetInt32())] : null,
            l.TryGetProperty("characters", out var ch) ? [.. ch.EnumerateArray().Select(x => (byte)x.GetInt32())] : null,
            l.TryGetProperty("itemClasses", out var ic) ? [.. ic.EnumerateArray().Select(x => (byte)x.GetInt32())] : null,
            l.TryGetProperty("portalAo", out var pao) && pao.ValueKind == JsonValueKind.String ? pao.GetString() : null);
    }
}
