// Any Ammo - plugin builder.
//
// Generates AnyAmmo.esp and src/papyrus/AnyAmmo/Forms.psc from one table.
// Vanilla records are referenced by FormKey, resolved from the user's own Fallout4.esm at build
// time. The one exception is the long-range mini nuke: a new projectile record whose fields are
// copied from the vanilla Fat Man projectile and then retuned (no vanilla record is overridden).
//
// usage: PluginBuilder <Fallout4 Data dir> <out esp path> <out Forms.psc path>
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Noggog;

if (args.Length < 3) { Console.Error.WriteLine("usage: PluginBuilder <DataDir> <out.esp> <Forms.psc>"); return 2; }
string dataDir = args[0], outEsp = args[1], outPsc = args[2];
const string PluginName = "AnyAmmo.esp";

using var master = Fallout4Mod.CreateFromBinaryOverlay(Path.Combine(dataDir, "Fallout4.esm"), Fallout4Release.Fallout4);
var byEdid = new Dictionary<string, IMajorRecordGetter>(StringComparer.OrdinalIgnoreCase);
foreach (var rec in master.EnumerateMajorRecords())
    if (rec.EditorID is { } e) byEdid.TryAdd(e, rec);

T Vanilla<T>(string edid) where T : class, IMajorRecordGetter =>
    byEdid.TryGetValue(edid, out var r)
        ? r as T ?? throw new Exception($"{edid} is a {r.Registration.Name}, expected {typeof(T).Name}")
        : throw new Exception($"Vanilla EditorID not found in Fallout4.esm: {edid}");

var mod = new Fallout4Mod(ModKey.FromFileName(PluginName), Fallout4Release.Fallout4);
mod.ModHeader.Author = "Any Ammo";
mod.ModHeader.Description = "Make any gun fire anything.";

var props = new List<(string Type, string Name, FormKey Key)>();

// ---------------------------------------------------------------- new projectile: long-range mini nuke
var nukeSrc = Vanilla<IProjectileGetter>("FatManProjectile");
var nukeFar = mod.Projectiles.DuplicateInAsNewRecord(nukeSrc);
nukeFar.EditorID = "ANYA_NukeLongRangeProjectile";
nukeFar.Speed = 6000;      // vanilla 1900
nukeFar.Gravity = 0.12f;   // vanilla 0.6
nukeFar.Range = 60000;     // vanilla 22000

// ---------------------------------------------------------------- ammunition types
// Proj:   projectile EditorID, or null = the projectile of the source weapon's ammo
// Source: vanilla weapon the look comes from (its ammo and impact set are borrowed); null = none
// Sound:  fire sound to swap in; null = keep the gun's own
var types = new (string Label, string? Proj, string? Source, string? Sound, int Page)[]
{
    // page 0: energy
    ("Laser (red)",             "LaserRifleBeamRed",      "LaserGun",          "WPNRifleLaserFire",              0),
    ("Laser (Institute blue)",  "LaserRifleBeamLtBlue",   "InstituteLaserGun", "WPNRifleLaserFire",              0),
    ("Plasma",                  "PlasmaProjectileLarge",  "PlasmaGun",         "WPNRiflePlasmaFireSemiPlayer",   0),
    ("Gauss slug",              "GaussRifleProjectile",   "GaussRifle",        null,                             0),
    ("Gamma burst",             "GammaGunProjectile",     "GammaGun",          "WPNPistolGammaFirePlayer",       0),
    ("Alien blaster",           "AlienBlasterProjectile", "AlienBlaster",      "WPNPistolAlienBlasterFirePlayer",0),
    ("Cryo bolt",               "CryoProjectile",         "Cryolator",         null,                             0),
    ("Flamethrower",            "FlamerProjectileStreamLong", "Flamer",        null,                             0),
    // page 1: explosives
    ("Mini nuke (long range)",  "@nukeFar",               "Fatman",            null,                             1),
    ("Mini nuke (classic lob)", "FatManProjectile",       "Fatman",            null,                             1),
    ("MIRV cluster nuke",       "FatManProjectileMIRV",   "Fatman",            null,                             1),
    ("Missile",                 "MissileProjectile",      "MissileLauncher",   null,                             1),
    ("Cannonball",              null,                     "Broadsider",        null,                             1),
    ("Frag grenade",            "fragGrenadeProjectile",  null,                null,                             1),
    ("Plasma grenade",          "PlasmaGrenadeProjectile",null,                null,                             1),
    ("Molotov",                 "MolotovCocktailProjectile", null,             null,                             1),
    // page 2: oddities
    ("Railway spike",           null,                     "RailwayRifle",      null,                             2),
    ("Flare",                   "AmmoFlareGunProjectile", "FlareGun",          "WPNPistolFlareGunFirePlayer",    2),
    ("Nuka grenade",            "nukaGrenadeProjectile",  null,                null,                             2),
    ("Cryo grenade",            "CryoGrenadeProjectile",  null,                null,                             2),
    ("Pulse grenade",           "PulseGrenadeProjectile", null,                null,                             2),
    ("Baseball grenade",        "BaseballGrenadeProjectile", null,             null,                             2),
    ("Liberty Prime laser",     "LibertyPrimeLaserProjectile", null,           null,                             2),
    ("Bloatfly maggots",        "BloatflyMaggot",         null,                null,                             2),
};

// ---------------------------------------------------------------- object mods
// Four sets, index-aligned with `types`:
//   Free      attach point NONE (works on any weapon, no patches), keeps the gun's own ammo
//   FreeAmmo  attach point NONE, also switches the ammo the gun consumes
//   Leg       fallback: ap_Legendary slot (replaces a legendary effect), keeps ammo
//   LegAmmo   fallback, switches ammo
var apLegendary = Vanilla<IKeywordGetter>("ap_Legendary").FormKey;
int modCount = 0;

WeaponModification NewMod(string edid, string name, string desc, bool legendarySlot)
{
    var m = new WeaponModification(mod.GetNextFormKey(), Fallout4Release.Fallout4)
    {
        EditorID = edid,
        Name = name,
        Description = desc,
        Priority = 250,   // vanilla muzzles are 50, legendary effects 100; ours must win
    };
    if (legendarySlot) m.AttachPoint.SetTo(apLegendary);
    mod.ObjectModifications.Add(m);
    modCount++;
    return m;
}
void SetForm(WeaponModification m, Weapon.Property p, FormKey target) =>
    m.Properties.Add(new ObjectModFormLinkIntProperty<Weapon.Property>
    {
        Property = p,
        Record = target.ToLink<IFallout4MajorRecordGetter>(),
        Value = 440,      // every vanilla form-link property carries this constant
        FunctionType = ObjectModProperty.FormLinkFunctionType.Set,
    });

var setNames = new[] { "Free", "FreeAmmo", "Leg", "LegAmmo" };
var lists = setNames.Select(n => { var l = mod.FormLists.AddNew("ANYA_Mods_" + n); props.Add(("FormList", "Mods" + n, l.FormKey)); return l; }).ToArray();

for (int i = 0; i < types.Length; i++)
{
    var t = types[i];
    var source = t.Source is null ? null : Vanilla<IWeaponGetter>(t.Source);
    var ammo = source is null || source.Ammo.IsNull ? null : source.Ammo.Resolve(master.ToImmutableLinkCache());
    FormKey proj = t.Proj == "@nukeFar" ? nukeFar.FormKey
        : t.Proj is not null ? Vanilla<IProjectileGetter>(t.Proj).FormKey
        : ammo is not null && !ammo.Projectile.IsNull ? ammo.Projectile.FormKey
        : throw new Exception($"{t.Label}: no projectile");
    string key = new string(t.Label.Where(char.IsLetterOrDigit).ToArray());

    for (int s = 0; s < 4; s++)
    {
        bool leg = s >= 2, useAmmo = s % 2 == 1 && ammo is not null;
        string desc = "Fires: " + t.Label + (useAmmo ? ". Uses " + (ammo!.Name?.String ?? "its own ammo") + "." : ". Uses the weapon's normal ammo.");
        var m = NewMod($"ANYA_mod_{setNames[s]}_{i:00}_{key}", "Any Ammo: " + t.Label, desc, leg);
        SetForm(m, Weapon.Property.OverrideProjectile, proj);
        if (source is not null && !source.ImpactDataSet.IsNull) SetForm(m, Weapon.Property.ImpactDataSet, source.ImpactDataSet.FormKey);
        if (t.Sound is not null) SetForm(m, Weapon.Property.AttackSound, Vanilla<ISoundDescriptorGetter>(t.Sound).FormKey);
        if (useAmmo) SetForm(m, Weapon.Property.Ammo, ammo!.FormKey);
        lists[s].Items.Add(m.FormKey.ToLink<IFallout4MajorRecordGetter>());
    }
}
// Blank mods: attaching one evicts whatever of ours sits in that slot; it is then removed itself.
props.Add(("ObjectMod", "BlankFree", NewMod("ANYA_mod_Blank_Free", "Any Ammo: none", "No effect.", false).FormKey));
props.Add(("ObjectMod", "BlankLeg", NewMod("ANYA_mod_Blank_Leg", "Any Ammo: none", "No effect.", true).FormKey));

// ---------------------------------------------------------------- settings
void NewGlobal(string edid, string prop, float value)
{
    var g = new GlobalFloat(mod.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = edid, Data = value };
    mod.Globals.Add(g);
    props.Add(("GlobalVariable", prop, g.FormKey));
}
NewGlobal("ANYA_ConvertAmmo", "ConvertAmmo", 0);       // 0 keep the gun's ammo, 1 also switch the ammo it consumes
NewGlobal("ANYA_LegendarySlot", "LegendarySlot", 0);   // 0 NONE slot, 1 fallback: legendary slot
NewGlobal("ANYA_Isolate", "Isolate", 1);               // 1 set spare copies of the gun aside while converting
NewGlobal("ANYA_Debug", "DebugLog", 1);                // 1 write Logs\Script\User\AnyAmmo.0.log

// ---------------------------------------------------------------- hidden container for spare copies
var holding = mod.Containers.AddNew("ANYA_Holding");
holding.Name = "Any Ammo holding";
props.Add(("Form", "HoldingBase", holding.FormKey));

// ---------------------------------------------------------------- menus
Message NewMessage(string edid, string prop, string title, string body, IEnumerable<string> buttons)
{
    var m = mod.Messages.AddNew(edid);
    m.Name = title;
    m.Description = body;
    m.Flags = Message.Flag.MessageBox;
    foreach (var b in buttons) m.MenuButtons.Add(new MessageButton { Text = b });
    props.Add(("Message", prop, m.FormKey));
    return m;
}
NewMessage("ANYA_MenuMain", "MenuMain", "Any Ammo",
    "Pick what the weapon in your hands fires. The change stays on that weapon until you set it back.",
    new[] { "Energy...", "Explosives...", "Oddities...", "Back to normal", "Load my last pick", "Options...", "Close" });
var pageNames = new[] { "Energy", "Explosives", "Oddities" };
for (int p = 0; p < 3; p++)
{
    var labels = types.Where(t => t.Page == p).Select(t => t.Label).ToList();
    if (labels.Count != 8) throw new Exception($"page {p} must have exactly 8 entries (script assumes it), has {labels.Count}");
    NewMessage("ANYA_Menu" + pageNames[p], "Menu" + pageNames[p], "Any Ammo: " + pageNames[p], "Applied to the weapon you are holding.", labels.Append("Back"));
}
NewMessage("ANYA_MenuOptions", "MenuOptions", "Any Ammo: Options",
    "Ammo: keep feeding the gun its normal ammo, or make it consume the new type (fusion cells, mini nukes...). Grenade types have no ammo and always use the gun's own.\n\nSlot: 'free' works on any weapon and keeps legendary effects. 'Legendary' is a fallback that REPLACES the weapon's legendary effect; only use it if 'free' does nothing.",
    new[] { "Ammo: keep the gun's own", "Ammo: use the new type", "Slot: free (normal)", "Slot: legendary (fallback)", "Back" });

// ---------------------------------------------------------------- items that open the menu
Ingestible NewItem(string edid, string prop, string name, string desc)
{
    var a = mod.Ingestibles.AddNew(edid);
    a.Name = name;
    a.Description = desc;
    a.Model = new Model { File = "Props\\PipboyMiscItems\\PipboyMisc01.nif" };
    a.Weight = 0;
    // A real (zero-strength) effect, so the game treats it as an ordinary usable aid item.
    a.Flags = Ingestible.Flag.NoAutoCalc;
    var fx = new Effect { Data = new EffectData { Magnitude = 0, Area = 0, Duration = 0 } };
    fx.BaseEffect.SetTo(Vanilla<IMagicEffectGetter>("RestoreHealthFood").FormKey);
    a.Effects.Add(fx);
    props.Add(("Potion", prop, a.FormKey));
    return a;
}
NewItem("ANYA_Selector", "Selector", "Any Ammo Selector", "Choose what your drawn weapon fires. Favorite it for a hotkey.");
NewItem("ANYA_Quick", "Quick", "Any Ammo: Load Last Pick", "Loads your last Any Ammo pick into the weapon you are holding. Favorite it for a hotkey.");

// ---------------------------------------------------------------- quest + scripts
var quest = mod.Quests.AddNew("ANYA_Main");
quest.Name = "Any Ammo";
quest.Data = new QuestData { Flags = Quest.Flag.StartGameEnabled | Quest.Flag.RunOnce, Priority = 30 };
var forms = new ScriptEntry { Name = "AnyAmmo:Forms", Flags = ScriptEntry.Flag.Local };
foreach (var (type, name, key) in props)
    forms.Properties.Add(new ScriptObjectProperty { Name = name, Flags = ScriptProperty.Flag.Edited, Object = key.ToLink<IFallout4MajorRecordGetter>() });
quest.VirtualMachineAdapter = new QuestAdapter();
quest.VirtualMachineAdapter.Scripts.Add(forms);
quest.VirtualMachineAdapter.Scripts.Add(new ScriptEntry { Name = "AnyAmmo:Switcher", Flags = ScriptEntry.Flag.Local });

// ---------------------------------------------------------------- write
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outEsp))!);
mod.WriteToBinary(outEsp);
Console.WriteLine($"wrote {outEsp}  ({new FileInfo(outEsp).Length} bytes, {mod.EnumerateMajorRecords().Count()} records, {modCount} object mods, {types.Length} ammo types)");

var sb = new System.Text.StringBuilder();
sb.AppendLine("Scriptname AnyAmmo:Forms extends Quest");
sb.AppendLine("{ GENERATED by tools/PluginBuilder - do not edit. }");
sb.AppendLine();
foreach (var (type, name, key) in props) sb.AppendLine($"{type} Property {name} Auto Const");
sb.AppendLine();
sb.AppendLine("; ammo type names, index-aligned with the four Mods* form lists");
sb.AppendLine("String Function TypeName(int i)");
for (int i = 0; i < types.Length; i++)
    sb.AppendLine($"  {(i == 0 ? "If" : "ElseIf")} i == {i}\n    Return \"{types[i].Label}\"");
sb.AppendLine("  EndIf\n  Return \"?\"\nEndFunction");
sb.AppendLine();
sb.AppendLine($"Int Function TypeCount()\n  Return {types.Length}\nEndFunction");
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPsc))!);
File.WriteAllText(outPsc, sb.ToString());
Console.WriteLine($"wrote {outPsc}  ({props.Count} properties)");

// research aid: does the base game ship usable items with no effects? (our menu items have none)
var effectless = master.Ingestibles.Where(a => a.Effects.Count == 0).Select(a => a.EditorID).Take(8).ToList();
Console.WriteLine($"note: vanilla ingestibles with no effects: {master.Ingestibles.Count(a => a.Effects.Count == 0)} e.g. {string.Join(", ", effectless)}");
return 0;
