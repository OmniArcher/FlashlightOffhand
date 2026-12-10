# Flashlight Offhand

Hold a loose flashlight in your off hand while you use a pistol, for SPT (Single Player Tarkov).

Carry a flashlight in your tactical vest or pockets. Draw a pistol or revolver, and your character holds the light in the support hand, in a Harries-style grip under the shooting wrist. The beam follows the barrel. Press the normal tactical key (T) to switch the light on and off, and the mode key to change its mode.

## Features

- **Harries hold** with pistols and revolvers. The light hand braces the shooting wrist, in hip fire and in ADS.
- **Shoulder swap support.** In the left stance, the hands change places: the pistol is in the left hand and the right hand holds the light.
- **Uses a light you already carry.** The mod takes the first loose flashlight (or light/laser combo) in your vest or pockets. No new slot and no new item.
- **Vanilla controls.** T toggles the light, the mode key changes the mode.
- **Steps aside when needed.** The light hides during reloads, sprinting and vaulting, and when the pistol already has a light attached. The hand lets go for doors and other interactions.
- **Bots see the light** like any other tactical light.
- **Small ergonomics penalty** while you hold the light (10 %, set in F12).
- **Batteries Recharged support.** With a [Batteries Recharged](https://github.com/OmniArcher/BatteriesRecharged) version newer than 1.1.1, the held light drains its battery and switches off when it is empty.

## Requirements

- SPT 4.1.x
- No other mods required.

## Installation

Extract the zip into your SPT folder (the folder with `EscapeFromTarkov.exe`). The plugin goes to `BepInEx\plugins\FlashlightOffhand`.

To remove the mod, delete that folder.

## Settings (F12)

- **Enabled**: turns the mod on or off.
- **Hands**: allow pistols (on). Knife and empty hands are experimental and off by default.
- **Keep light on when switching hands**.
- **Ergonomics penalty %**: default 10.

## Known limits

- **Fika:** the held light is not synced yet. Other players may not see it.
- Knife and empty-hands holds are experimental.

## Building

Open `FlashlightOffhand.Client` and build against your SPT folder: `dotnet build -p:SptDir="C:\path\to\SPT"`. `build-release.ps1` makes the release zip.

## License

MIT. See `LICENSE`.
