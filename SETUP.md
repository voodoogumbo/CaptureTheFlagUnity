# Capture the Flag - Unity Project Setup

## Prerequisites
- **Unity 6 LTS** (6.3+) via Unity Hub
- **Steam account** + Steamworks developer access ($100 fee)

## Quick Start

### 1. Create Unity Project
1. Open **Unity Hub** > **New Project**
2. Select **2D (URP)** template
3. Name it `CaptureTheFlag`, choose location
4. Click **Create project**

### 2. Import Scripts
Copy the contents of this `Assets/` folder into your Unity project's `Assets/` folder:
```
cp -r Assets/Scripts /path/to/your/UnityProject/Assets/
```

### 3. Set Up Scene
1. Open the default scene (SampleScene)
2. Create an empty GameObject: **GameObject > Create Empty**
3. Name it `GameBootstrap`
4. Add component: **CTF > GameBootstrap**
5. Press **Play** - the game auto-creates all managers

The game uses Unity's OnGUI for rendering as a starting point. This gets
you a fully playable game immediately. For production, replace with:

### 4. Production Upgrades (TODO)
- [ ] Replace OnGUI rendering with **Tilemap** for the board
- [ ] Replace OnGUI units with **Sprite GameObjects**
- [ ] Replace OnGUI HUD with **Canvas UI** (TextMeshPro)
- [ ] Add proper **sprite assets** (replace procedural drawing)
- [ ] Add **particle effects** for captures, flag grabs
- [ ] Add **background music**
- [ ] Add **main menu** scene
- [ ] Add **save/load** system
- [ ] Add **controller support** (Input System)
- [ ] Add **settings menu** (volume, resolution)

### 5. Steam Integration
1. Register at [partner.steamgames.com](https://partner.steamgames.com)
2. Pay $100 Steam Direct fee
3. Download **Steamworks.NET** from GitHub releases
4. Import the .unitypackage into Unity
5. Add `steam_appid.txt` to project root with your App ID
6. Implement: achievements, cloud saves, Steam overlay

### Build Settings
- **Platform**: PC, Mac & Linux Standalone
- **Resolution**: Fullscreen, default resolution
- **Company Name / Product Name**: Set in Player Settings

## Architecture

```
Scripts/
├── Core/
│   ├── GameData.cs        - Enums, roles, terrain definitions
│   ├── Unit.cs            - Character data model
│   ├── MapGenerator.cs    - Procedural map generation
│   ├── Pathfinding.cs     - Dijkstra movement range
│   ├── FogOfWar.cs        - Line-of-sight visibility
│   ├── GameManager.cs     - Central game state & logic
│   ├── BoardRenderer.cs   - OnGUI rendering (replace with Tilemap)
│   ├── InputHandler.cs    - Mouse & keyboard input
│   └── GameBootstrap.cs   - Scene setup / wiring
├── AI/
│   └── AIController.cs    - AI opponent (9 role strategies)
├── Audio/
│   └── AudioManager.cs    - Procedural sound effects
└── UI/
    └── UIController.cs    - Game log & UI state
```

All game logic from the web version is ported 1:1 to C#.
