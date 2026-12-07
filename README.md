# Any Ammo

Make any gun in Fallout 4 fire anything. A shotgun that shoots lasers. A pipe pistol that shoots
mini nukes that actually go somewhere. Switch whenever you like from a hotkey.

**Status: built, never run.** The plugin generates and the scripts compile, and the generated
records have been read back and checked. It has **not been loaded in the game yet**, so nothing
below is confirmed to work. See [What is unverified](#what-is-unverified).

## Using it

You get two aid items. Favorite them to put them on hotkeys.

- **Any Ammo Selector** opens a menu: pick a type and the gun in your hands fires it from then on.
- **Any Ammo: Load Last Pick** puts your last pick into whatever gun you are holding now, no menu.

The change belongs to that one gun and survives saving, dropping and handing it to a companion.
**Back to normal** in the menu removes it.

### Ammunition types

| Energy | Explosives | Oddities |
|---|---|---|
| Laser (red) | Mini nuke (long range) | Railway spike |
| Laser (Institute blue) | Mini nuke (classic lob) | Flare |
| Plasma | MIRV cluster nuke | Nuka grenade |
| Gauss slug | Missile | Cryo grenade |
| Gamma burst | Cannonball | Pulse grenade |
| Alien blaster | Frag grenade | Baseball grenade |
| Cryo bolt | Plasma grenade | Liberty Prime laser |
| Flamethrower | Molotov | Bloatfly maggots |

The long-range mini nuke is a new projectile: three times the vanilla speed and a fifth of the
drop, so it flies nearly flat instead of lobbing.

A gun fires as many projectiles as it always did. A shotgun firing mini nukes fires a whole
spread of them. That is on you.

### Options

- **Ammo: keep the gun's own** (default). The pipe pistol still eats .38 and fires nukes.
- **Ammo: use the new type.** The gun consumes fusion cells, mini nukes, missiles and so on.
  Grenade types have no ammo and always use the gun's own.
- **Slot: free** (default) works on any weapon and leaves legendary effects alone.
- **Slot: legendary** is a fallback that *replaces* the weapon's legendary effect. Only for the case
  where "free" does nothing.

### Console

```
cqf ANYA_Main Menu          open the menu
cqf ANYA_Main Apply 8       apply type 0-23 (table order: down each column, left to right)
cqf ANYA_Main Clear         back to normal
cqf ANYA_Main LoadLast
cqf ANYA_Main GiveItems     get the two items back
cqf ANYA_Main Status
```

## Requirements

Fallout 4 runtime 1.11.240, base game. No F4SE, no DLC, no other mods.

## How it works

Each type is an Object Mod that sets the weapon's *Override Projectile*, plus matching impact
effects, for some types the fire sound, and optionally the ammo consumed. This is the same
mechanism the base game uses for the MIRV launcher and suppressors.

Weapon mods normally need an attach point that the weapon record lists, which would mean patching
every gun. These mods use attach point **NONE**, which the engine accepts on any weapon, so no
weapon record is touched and guns added by other mods work too. Credit for discovering that goes
to IDEK and to spacefiddle, who documented it for the Perforation mod.

No vanilla record is edited. The plugin is generated on your machine from your own
`Fallout4.esm`; nothing from the game is in this repository.

## What is unverified

Everything in game. In rough order of risk:

1. **The NONE attach point on runtime 1.11.240.** It is documented by other mod authors and their
   page was updated in 2026, but I have not seen it work here. The legendary-slot option exists in
   case it does not.
2. **Which copy gets converted when you carry several of the same gun.** The game's functions do
   not target the gun in your hands specifically. The script parks the spare copies in a hidden
   container for a moment so only one candidate is left, then returns them. Untested.
3. **Whether the gun updates in your hands straight away** or needs re-drawing. The script
   re-equips it if it ends up holstered.
4. **How each projectile behaves out of the wrong gun**: flamer and cryo streams from single-shot
   guns, grenades as bullets, the Liberty Prime laser, maggots.
5. The fire-sound swap, which is only set for laser, plasma, gamma, alien blaster and flare.
6. Damage is still the gun's own, plus whatever the projectile's explosion does. A laser from a
   shotgun does shotgun damage.

## Building

```bash
bash scripts/build.sh          # plugin + scripts into build/
bash scripts/build.sh --lab    # also stage into the Mod Organizer test instance
```

Needs the .NET SDK, Caprica, and decompiled base-game script headers; paths are set by environment
variables at the top of the script. To add an ammo type, add a row to the table in
`tools/PluginBuilder/Program.cs` (each menu page must hold exactly eight).

## Install

Copy from `build/` into a mod-manager mod:

```
AnyAmmo.esp
Scripts/AnyAmmo/Switcher.pex
Scripts/AnyAmmo/Forms.pex
```

Loose scripts need `bInvalidateOlderFiles=1` and `sResourceDataDirsFinal=` under `[Archive]` in
`Fallout4Custom.ini`. Try it on a test save first.

## License

MIT, see [LICENSE](LICENSE). It covers this project's own source and documentation, not Fallout 4.
Fallout 4 is a trademark of Bethesda Softworks LLC; this project is not affiliated with or endorsed
by Bethesda.

The plugin generator in `tools/` uses [Mutagen](https://github.com/Mutagen-Modding/Mutagen) as a
NuGet dependency, and Mutagen is GPL-3.0. Its source here is MIT, but a compiled build of the
generator that bundles Mutagen falls under GPL-3.0 terms if you redistribute it.
