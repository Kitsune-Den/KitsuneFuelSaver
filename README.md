# KitsuneFuelSaver

🦊 **Part of the [Kitsune Systems Collection](https://github.com/Kitsune-Den)** ~
[KitsunePvPExtended](https://github.com/Kitsune-Den/KitsunePvPExtended) ·
[KitsuneTrapXP](https://github.com/Kitsune-Den/KitsuneTrapXP) ·
[KitsuneZombieReach](https://github.com/Kitsune-Den/KitsuneZombieReach) ·
[KitsuneKitchen7D](https://github.com/Kitsune-Den/KitsuneKitchen7D) ·
[KitsuneFoxacary](https://github.com/Kitsune-Den/KitsuneFoxacary)

![KitsuneFuelSaver banner](assets/KitsuneFuelSaver-banner.jpg)

[![Download on Nexus Mods](https://img.shields.io/badge/Download-Nexus_Mods-da8e35?style=flat&logo=nexusmods&logoColor=white)](https://www.nexusmods.com/7daystodie/mods/10231)
[![Latest Release](https://img.shields.io/github/v/release/Kitsune-Den/KitsuneFuelSaver?style=flat&color=teal)](https://github.com/Kitsune-Den/KitsuneFuelSaver/releases)
[![Discord](https://img.shields.io/badge/Discord-Kitsune_Den-5865F2?style=flat&logo=discord&logoColor=white)](https://kitsuneden.net/discord)
[![Twitter](https://img.shields.io/badge/Twitter-@AdaInTheLab-1DA1F2?style=flat&logo=x&logoColor=white)](https://x.com/AdaInTheLab)
[![License](https://img.shields.io/github/license/Kitsune-Den/KitsuneFuelSaver?style=flat)](LICENSE)

You know that thing where you queue up 20 iron in the forge, go fight zombies for an hour, come back, and the forge is still burning through fuel like it forgot it was done three smelts ago?

Yea. This fixes that.

When the craft queue hits zero and there's nothing left to smelt, the fire goes out. Fuel already in the slot stays in the slot. Relight it next time. No more babysitting.

There was a mod that did exactly this back in the A16-ish days and it was the first thing I installed every playthrough. TFP never shipped it. I don't know why. Maybe they think micromanaging fuel while six zombies chew your legs off is a design choice. So.

Here it is. Again. For V3.0.

## Install

1. Grab `KitsuneFuelSaver-v1.2.0.zip` from the [Releases](https://github.com/Kitsune-Den/KitsuneFuelSaver/releases) page
2. Extract so `Mods/KitsuneFuelSaver/` ends up in your 7D2D install
3. Launch. You should see `[KitsuneFuelSaver] Loading Harmony patches` in the log

Three files in the mod folder: `ModInfo.xml`, `KitsuneFuelSaver.dll`, and `0Harmony.dll`. The Harmony DLL is bundled for self-containment. V3.0 ships its own copy via the `0_TFP_Harmony` core mod, and the bundled one is byte-identical to it, so there's no version conflict either way.

**Server-side is enough.** `TileEntityWorkstation.UpdateTick` runs on the host (your machine in single-player, the host in listen/P2P, the dedi box for dedicated servers). Clients see the effect through the normal state-sync path, so joining players don't need the mod installed. Dedi admins can drop it in and nobody else has to do anything.

**Watching the fire with the window open?** While a station's window is open, the window runs the fire, not the host. In single-player and on a listen host that's covered: the fire goes out the moment the last item finishes. On a dedicated server, a player without the mod sees the fire go out when they close the window instead. Players who want it to go out while they watch can install the mod on their own game too. It's harmless either way.

## What it actually does

Harmony postfix on `TileEntityWorkstation.UpdateTick`. After the game's normal tick, it checks four things:

- Is the station burning?
- Does it have the fuel module?
- Is the craft queue empty?
- For forges and campfires: is the raw input empty?

Yes to all four, it flips `IsBurning` to false.

A second postfix on the workstation window (`XUiC_WorkstationWindowGroup.Update`) does the same check while the window is open, because the open window owns the craft queue and the host patch stays out of its way. It only turns the fire off when work runs out, so if you light the fire first and load it after, the mod won't fight you. You'll hear the fire die, same as pressing Turn Off.

That's the whole mod. About 100 lines of C#.

Non-fueled stations (chem bench, workbench, cement mixer) don't have a fuel module, so the patch short-circuits on them. No weird side effects, no state corruption, it just doesn't do anything to workstations that wouldn't benefit.

## Build it yourself

You need .NET SDK 8+ and a copy of the game. A few of the reference DLLs aren't redistributable so they live outside the repo. Pull these out of your `7DaysToDie_Data/Managed/` folder and drop them in `libs/`:

```
Assembly-CSharp.dll
Assembly-CSharp-firstpass.dll
LogLibrary.dll
UnityEngine.dll
UnityEngine.CoreModule.dll
```

You'll also need `0Harmony.dll`. Grab it from `Mods/0_TFP_Harmony/0Harmony.dll` in your game install (V3.0 ships it there), from any other Harmony-based 7D2D mod, or download the latest HarmonyX release for .NET Framework 4.8.

Then:

```
dotnet build -c Release
```

The build outputs straight into the `KitsuneFuelSaver/` folder. That folder is the shippable mod, ready to drop into `Mods/`.

## Compatibility

Built against V3.0 "Dead Hot Summer." Recompiled against the 3.0 game assemblies, and the patched members plus the `TileEntityWorkstation.Module` indices (`Fuel = 3`, `Material_Input = 4`) are verified present and unchanged in 3.0. The state flip goes through `IsBurning`'s setter which already calls `setModified()`, so dedi sync should work through the normal vanilla path. If you hit a case where it doesn't, open an issue.

1.2.0 is built against V3.4 (b10), and the patched members are checked present on the V3.4 dedicated server too.

No load order needed. It ships its own Harmony, patches a vanilla class as a postfix, and coexists with other Harmony mods.

One caveat: if you're running a big overhaul (Darkness Falls, Undead Legacy, etc.) that subclasses `TileEntityWorkstation` instead of using it directly, the patch may not fire on their custom forges. It won't break anything, just won't do its job on those specific stations. Easy fix if that comes up.

## License

[CC BY-NC-SA 4.0](LICENSE), with an extra permission for servers that make money: see [NOTICE.md](NOTICE.md). In short: play it, change it and share it, with credit, not for sale, and with changed versions under the same license.
