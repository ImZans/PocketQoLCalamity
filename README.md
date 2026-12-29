# Pocket Calamity QoL (v0.1.0)

Official **Calamity Mod** companion addon for **Pocket QoL**, designed for **tML Pocket Launcher** (Android) and desktop tModLoader (`v2026.10.3.1`).  
**Author:** SunKing (zantod_)  
**Requires:** `PocketQoL` (and `CalamityMod` to activate Calamity-specific features)

## Features (All 100% Toggleable in Mod Configuration)

### Detectors & Navigation
- **Calamity Structure & Lab Detector:** Arrows + distance to **Draedon's Arsenal Labs**, **Sky Planetoids**, **Unlooted Calamity Shrines**, and **Abyss Treasure Chests**.
- **Calamity Ore & Crystal Detector + Special VeinMiner:** Arrows to nearby Calamity ores/crystals (*Aerialite, Cryonic, Charred, Perennial, Scoria, Astral, Exodium, Uelibloom, Auric, Sea Prism, Lumenyl*) plus VeinMiner support for special crystals.
- **Calamity Rare Creature & Mini-Boss Detector + No-Despawn:** Chat alerts, arrows, and anti-despawn for *???/Anahita, Cnidrion, Giant Clam, Cloud/Earth Elemental, Reaper Shark, Colossal Squid, Eidolon Wyrm, Great Sand Shark, Plaguebringer, Mauler, Nuclear Terror*.

### 7 Movable Mobile HUD Action Buttons (`Edit UI → Mod UI`)
- **Rage Button** (live `%` readout + crimson glow at 100%)
- **Adrenaline Button** (live `%` readout + cyan glow at 100%)
- **One-Tap Dash Button** (Calamity + vanilla directional dash)
- **Normality Relocator / Rod of Harmony / Rod of Discord Button**
- **Armor Set Bonus Button** (triggers Calamity armor active abilities)
- **Accessory Ability Button** (triggers equipped Calamity `Accessory1..7` abilities)
- **Weapon / Held Item Ability Button** (triggers Calamity `HeldItem` keybind + weapon Right-Click Alt-Use)

### Combat, Reforge & Survival QoL
- **Auto-Activate Rage / Adrenaline / Armor Set Bonus** during boss fights *(optional)*.
- **Rogue Stealth Strike Helper** — holds Rogue weapon attacks until Stealth reaches 100% *(optional)*.
- **Calamity Prefixes in Choose Reforge** — adds *Flawless, Hefty, Mighty, Lethal, Serrated, Vicious, Glorious, Sharp* and *Silent, Dauntless, Invigorating, Friendly* at the Goblin Tinkerer.
- **Abyss Low-Breath Warning** — pulsing cyan vignette + alert sound in the Abyss.
- **No-Wait Post-Boss Respawn** — fast respawn once no boss is active.

## Install on Android (tML Pocket Launcher)
1. Install and enable **Pocket QoL** (`PocketQoL.tmod` v1.3.0+) and **Calamity Mod**.
2. Import `dist/PocketQoLCalamity.tmod` via **Mods → Add mod → Local TMOD import**.
3. Enable **Pocket Calamity QoL** and launch!

## Build from source
```bash
bash scripts/build.sh
```
