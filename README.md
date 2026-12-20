# Targeting Tools

A small BepInEx mod for [Nuclear Option](https://store.steampowered.com/app/2168680/Nuclear_Option/) (0.35) that adds two targeting conveniences. It is client-side only and does not change the MFD target filters.

## Features

### AA-only select (hold)

Hold a key or joystick button while selecting targets on the HUD (tap or paint) and only anti-air units and radars are selected. Release it and selection works normally again.

What counts as anti-air:

- Any unit named in `BepInEx/config/com.anomaly44.targetingtools_AA_Units.cfg` (one unit name per line, editable).
- Any ground or naval unit that carries a radar (option "Include Any Radar Unit", on by default).
- Friendly units are skipped while the modifier is held (option "Ignore Friendly Units", on by default).

### Save / recall targets

- **Save** remembers the units you currently have selected, in order.
- **Recall** selects them again. By default it replaces the current selection; "Add To Current Selection" makes it add instead.

Recall only restores units that are still alive and still known to your faction, so it never reveals anything you could not select by hand. There is one save slot and it is cleared when the mission ends.

## Binding

Open the BepInEx Configuration Manager in game (F1) and find **Targeting Tools**. Each of the three actions has:

- **Key** - a keyboard key.
- **Bind Joystick Button** - tick it, then press the joystick/HOTAS button you want. It unticks itself once captured. Hat switch directions cannot be bound.

## Install

Requires BepInEx 5. Copy `TargetingTools.dll` into `Nuclear Option/BepInEx/plugins/`.

## Build

```
dotnet build TargetingTools/TargetingTools.csproj -c Release -p:Game_Path="<...>\Nuclear Option\NuclearOption_Data\Managed"
```

`Game_Path` defaults to the standard Steam install location.

## AI assistance

This mod was developed with AI assistance (Claude).
