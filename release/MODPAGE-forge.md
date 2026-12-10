# 🔦 Flashlight Offhand

## Mod info {.tabset}

### Description

**Hold a flashlight in your off hand while you shoot a pistol.**

Carry a flashlight in your vest or pockets. Draw a pistol or revolver, and your character holds the light in the support hand, in a Harries-style grip under the shooting wrist. The beam follows the barrel. Press the normal tactical key (T) to switch it on and off.

> **SPT version:** 4.1.x  |  **Required mods:** none

Source code (MIT): [github.com/OmniArcher/FlashlightOffhand](https://github.com/OmniArcher/FlashlightOffhand)

### Features

- **Harries hold** with pistols and revolvers, in hip fire and in ADS.
- **Shoulder swap support** – in the left stance the pistol moves to the left hand, and the right hand holds the light.
- **Uses a light you already carry** – the first loose flashlight or light/laser combo in your vest or pockets. No new slot, no new item.
- **Vanilla controls** – T toggles the light, the mode key changes its mode.
- **Steps aside when needed** – hidden during reloads, sprinting and vaulting, and when the pistol already has a light. The hand lets go for doors.
- **Bots see the light** like any other tactical light.
- **Small ergonomics penalty** while you hold the light (10 %, F12).
- **Batteries Recharged support** – with a Batteries Recharged version newer than 1.1.1, the held light drains its battery and switches off when it is empty.

### Images

<!-- Add screenshots here. -->

### Installation

Extract the zip into your SPT folder (the folder with `EscapeFromTarkov.exe`). The plugin goes to `BepInEx\plugins\FlashlightOffhand`.

#### Update

Delete the old `BepInEx\plugins\FlashlightOffhand` folder, then extract the new zip.

#### Uninstall

Delete `BepInEx\plugins\FlashlightOffhand`.

### Settings

Open F12 (BepInEx Configuration Manager):

- **Enabled** – turns the mod on or off.
- **Allow pistols** – on by default. **Allow knife** and **Allow empty hands** are experimental and off by default.
- **Keep light on when switching hands**.
- **Ergonomics penalty %** – default 10.

### Known limits

- **Fika:** the held light is not synced yet. Other players may not see it.
- The knife and empty-hands holds are experimental.
