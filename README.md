# Sunfall Haven

<p align="center">
  <strong>A Stylized 3D Low-Poly Adventure &amp; Platformer built with Unity 6</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Unity-6000.3.24f1%20(6.3%20LTS)-000000?style=for-the-badge&logo=unity&logoColor=white" alt="Unity Version" />
  <img src="https://img.shields.io/badge/Render%20Pipeline-URP%2017.3.0-2B5F8A?style=for-the-badge" alt="URP" />
  <img src="https://img.shields.io/badge/Language-C%23-512BD4?style=for-the-badge&logo=csharp&logoColor=white" alt="C#" />
  <img src="https://img.shields.io/badge/Input-Unity%20Input%20System-2E8B57?style=for-the-badge" alt="Input System" />
</p>

---

## About the Game

After a shipwreck, you wash ashore on **Sunfall Haven** — a warm, stylized low-poly island concealing an ancient sealed lighthouse and a legendary treasure. To unlock the lighthouse and claim the treasure, you must explore three distinct locations, overcome platforming and survival hazards, and complete a sequential chain of objectives.

### Team — **Pokedex Lab**
- **Adeliya** — UI / UX & Game Design
- **Ademai** — Level Design, 3D Environments, Animations & Audio
- **Nurasyl** — Lead Programmer (Core Gameplay, Physics, Interactions, Progression & Integration)

---

## Gameplay & Locations

### 1. Beach (`Assets/Scenes/Beach.unity`)
- **Objective:** Cross the coastal crate obstacle course, find the **Machete**, and unlock the portal to the Jungle.
- **Mechanics:**
  - Moving crate pairs (`BeachCratePairs`) and **disappearing black crates** (`DisappearingPlatform`) that shake and vanish ~2 seconds after landing, restoring on respawn.
  - Water and ground hazard zones (`HazardZone`) that return the player to the start checkpoint (`Checkpoint`).
  - Collecting the **Machete** (`PickupItem`) equips it visually in the character's hand (`PlayerMacheteDisplay`) and unlocks the bridge portal (`ScenePortal`).

### 2. Jungle (`Assets/Scenes/Jungle_Work.unity`)
- **Objective:** Clear blocked jungle paths with the Machete, survive wildlife and deadly pines, cross the bridge, and open the portal to the Lighthouse.
- **Mechanics:**
  - **Cuttable trees** (`CuttableTree`) requiring the Machete (`E`), with automatic restoration if the player dies in the Jungle.
  - **Deadly white pine trees** (`DeadlyWhiteTree`) with an Inspector-configurable kill radius.
  - **NavMesh predators** — Wolf & Bear (`JungleHunt`, `JunglePredator`, `JunglePredatorAudio`) patrolling and hunting the player, with smaller white trees (`TrapWhiteTree`) acting as safe shelter zones.
  - River hazard (`HazardZone`) and a progression portal (`JunglePortal`) gated by the cut-tree objective.

### 3. Lighthouse (`Assets/Scenes/Lighthouse.unity`)
- **Objective:** Conquer a 3-island timed challenge under **2 minutes** (`LighthouseTimer`), activate the Lighthouse, and open the Treasure Chest.
- **Mechanics:**
  - **Island 1:** Extinguish the campsite fire (`LighthouseCampfire`) and cut down all palms (`CuttableTree` group `Island1`) before the barrier (`IslandProgressionBarrier`) opens access to Island 2.
  - **Island 2:** Cut all pines (`Island2`) to unlock the **Lighthouse lever** (`LighthouseBeacon`), illuminating the beacon tower and opening the path to Island 3.
  - **Island 3:** Leap across to the final island and open the **Treasure Chest** (`VictoryChest`) to trigger the Victory screen (`YOU FOUND THE TREASURE!`).
  - **Water & Timer Hazards:** Stepping into water or running out of time restarts the Lighthouse level from the beginning.

---

## Controls

| Action | Key / Input |
| :--- | :--- |
| Move | `W` `A` `S` `D` / Arrow Keys |
| Sprint | `Left Shift` / `Right Shift` |
| Jump | `Space` |
| Look Around | `Mouse` (Free-look 3rd-person orbit camera) |
| Interact (Pick up, Cut, Extinguish, Activate, Open) | `E` |
| Pause Menu | `Esc` |
| Reset Saved Progress *(Play Mode debug)* | `F9` |

---

## Technical Architecture

### Core Gameplay (`Assets/Scripts/`)
- **Player & Camera:** `PlayerController` (smooth ground acceleration/deceleration, coyote time, jump buffering, animator & audio hooks), `ThirdPersonCamera` (orbit camera with `SphereCastAll` collision avoidance and live sensitivity).
- **Interaction & Inventory:** `IInteractable`, `PlayerInteraction` (`OverlapSphereNonAlloc` prompt detection), `PlayerInventory`, `PickupItem`, `PlayerMacheteDisplay`.
- **Checkpoints & Respawn:** `PlayerRespawn` (supports both checkpoint teleportation and full scene restart on death, plus cross-scene spawn point snapping), `Checkpoint`, `HazardZone`.
- **Level Mechanics:** `DisappearingPlatform`, `BeachCratePairs`, `CuttableTree`, `DeadlyWhiteTree`, `TrapWhiteTree`, `JungleHunt`, `JunglePredator`, `JunglePredatorAudio`, `ScenePortal`, `JunglePortal`, `LighthouseCampfire`, `LighthouseBeacon`, `IslandProgressionBarrier`, `LighthouseTimer`, `VictoryChest`.
- **Persistence & Flow:** `GameSaveSystem` (`PlayerPrefs` for collected items, opened passages, unlocked scene for `Continue`, audio & sensitivity settings) and `GameFlowManager` (pause, restart, defeat/victory flow).

### UI & Menus (`Assets/UI/` & `Assets/SunfallUI/`)
- **Main Menu & Explorer Selection:** `MainMenuController`, `ExplorerSelection`, `ExplorerOptions` (choose between **Man** and **Woman** character models).
- **Settings & Audio:** `SettingsManager`, `SettingsPanelView`, `AudioVolumeBinder` (Master / Music / SFX volume, quality presets, resolution, fullscreen, and mouse sensitivity persisted in `PlayerPrefs`).
- **In-Game HUD:** `SunfallInterface` (dynamic location badge, live step-by-step objective tracker, Machete indicator, Lighthouse countdown timer, contextual `[E]` prompts, toast notifications, water death overlay, pause & victory screens).

---

## Project Structure

```text
Unity-Team-Project/
├── Assets/
│   ├── Scenes/
│   │   ├── Beach.unity            # Level 1 — Coastal obstacle course & Machete
│   │   ├── Jungle_Work.unity      # Level 2 — Jungle paths, trees & predators
│   │   └── Lighthouse.unity       # Level 3 — Timed 3-island finale & Treasure
│   ├── Scripts/                   # Core gameplay, AI, progression & save systems
│   ├── Prefabs/
│   │   ├── Player/Player.prefab   # Third-person player prefab
│   │   └── Levels/                # Level blocking & obstacle prefabs
│   ├── SunfallUI/
│   │   ├── MainMenu.unity         # Entry scene (Main Menu)
│   │   └── SunfallInterface.cs    # Gameplay HUD, prompts, timer & pause/victory
│   ├── UI/                        # Menu controllers, explorer selection & settings
│   └── Settings/                  # URP & Volume profiles
├── Packages/manifest.json         # Unity 6 packages (URP 17.3, Input System 1.20, AI Navigation)
└── ProjectSettings/               # Build settings, tags & project configuration
```

---

## Getting Started

### Requirements
- **Unity:** `6000.3.24f1` (Unity 6.3 LTS)
- **Packages:** Universal RP (`17.3.0`), Input System (`1.20.0`), AI Navigation (`2.0.14`), TextMeshPro / UGUI (`2.0.0`)

### Running in Unity Editor
1. Clone the repository:
   ```bash
   git clone https://github.com/Nurasyl555/UnityF_temporarily.git
   ```
2. Open the `Unity-Team-Project` folder in **Unity Hub** with Unity `6000.3.24f1`.
3. Open `Assets/SunfallUI/MainMenu.unity` and press **Play** (`▶`).

### Building for PC (`Windows`)
1. Open **File → Build Profiles**.
2. Ensure the Scene List includes (with `MainMenu` at index `0`):
   - `Assets/SunfallUI/MainMenu.unity`
   - `Assets/Scenes/Beach.unity`
   - `Assets/Scenes/Jungle_Work.unity`
   - `Assets/Scenes/Lighthouse.unity`
3. Click **Build** (or **Build And Run**) and select an output folder outside `Assets/`.
