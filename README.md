# Hollow Village

> A top-down mystery RPG about a ghost who slowly discovers the truth behind a village that is not what it seems.

![C#](https://img.shields.io/badge/C%23-9B4F96?style=flat-square&logo=csharp&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![MonoGame](https://img.shields.io/badge/MonoGame-3.8-EF4B4B?style=flat-square)
![Genre](https://img.shields.io/badge/genre-top--down%20RPG-315A5A?style=flat-square)

## Overview

**Hollow Village** is a narrative-driven 2D RPG developed as a final programming project. The player controls a ghost who has lost most of his memories and does not initially realize that he is dead. By exploring a connected village, talking with its residents, collecting clues, and making dialogue choices, the player gradually uncovers the story behind the world.

This project focuses on combining gameplay systems with storytelling: data-driven maps and dialogue, reusable scene/entity classes, NPC interactions, an in-game world clock, sanity management, save/load support, and several possible endings.

## gameplay_demo

Watch the gameplay demo: [gameplay_demo](./gameplay_demo.mp4)

## Features

- **Top-down exploration** with free four-direction movement.
- **Connected world** made from external map files that transition when the player reaches a screen edge.
- **Data-driven dialogue system** using JSON scripts with branching choices and story flags.
- **NPC interactions** with unique characters, dialogue, and state-dependent behavior.
- **Mystery-driven progression** built around exploration, conversations, and discovering the protagonist's identity.
- **Ghost gameplay mechanics**, including interacting with corpses, acquiring a weapon, and managing a growing ghost population.
- **Sanity and world-clock systems** that create time pressure during exploration.
- **Multiple endings**, including a hidden true ending unlocked through story progression.
- **Save/load system** with progress persisted as JSON.
- **Pause and save menu** with resume, save, load, title menu, and quit options.
- **Adjustable display scale** from 100% to 200%, with the default set to 125% for easier viewing.
- **Pixel-art presentation** with custom characters, environments, UI panels, and animated player movement.

## Controls

| Action | Keyboard |
| --- | --- |
| Move | `WASD` or Arrow Keys |
| Interact / Talk / Continue | `Space` |
| Confirm menu option | `Enter` or `Space` |
| Select menu option | `W` / `S` or Up / Down |
| Open pause / save menu | `Esc` or `Tab` |
| Increase display size | `+` |
| Decrease display size | `-` |
| Attack / kill character in front | `K` |
| Select dialogue choice | `W` / `S` |
| Choose dialogue option | `Enter`, `Space`, or mouse click |

You can also change the display scale from **SCREEN SIZE** on the title screen. The game uses pixel-perfect scaling so the map, UI, and sprites grow together without blurring.

## Tech Stack

- **Language:** C#
- **Framework:** .NET 9
- **Game framework:** MonoGame DesktopGL 3.8
- **Content:** MonoGame Content Builder, PNG sprites, sprite fonts, and external text/JSON data
- **Architecture:** Scene-based game flow with reusable entities, collision handling, input abstraction, and service-style game systems

## Getting Started

### Requirements

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- A desktop environment supported by MonoGame DesktopGL

### Run the game

From the repository root:

```bash
dotnet restore MidtermTemplate/MidtermTemplate.csproj
dotnet run --project MidtermTemplate/MidtermTemplate.csproj
```

### Build a release version

```bash
dotnet build MidtermTemplate/MidtermTemplate.csproj -c Release
```

The project copies the external map and dialogue data into the build output automatically. If you move the executable manually, keep the generated `Data` directory and required assets beside it.

## Project Structure

```text
MidtermTemplate/
├── Engine/              # Base scene, entity, grid, collider, and UI primitives
├── Game/                # Player, NPCs, dialogue, save system, input, and scenes
├── Game/Scene/          # Title menu and main gameplay scene
├── Data/                # External level layouts and dialogue JSON files
├── NewAsset/            # Characters, environment tiles, and world sprites
├── Content/             # Sprite fonts and MonoGame content configuration
├── Game1.cs             # MonoGame application entry point and game loop
└── MidtermTemplate.csproj
```

## Implementation Highlights

### Data-driven world and dialogue

World layouts are stored as text maps in `Data/`, allowing levels to be edited without changing the scene code. Dialogue is stored as JSON scripts, making speaker text, choices, branches, and story flags easier to extend.

### Reusable game architecture

The game separates engine primitives from game-specific logic. Scenes control the overall flow, entities handle movement and collision, and systems such as dialogue and save/load manage cross-scene behavior.

### Persistent progression

The save system serializes the current game state to JSON, including story progress, NPC state, endings, and other progression data. The title screen detects whether a save is available before enabling the load option.

## Development Notes

This project was built incrementally from a basic gameplay template. The main development challenges were connecting narrative design with interactive systems, creating a reliable dialogue flow, maintaining NPC state across map transitions, and balancing the intended story scope with the time available for implementation.

The project is intentionally presented as a work-in-progress student game. Some planned worldbuilding and ghost-duplication behavior remain areas for future refinement.

## Future Improvements

- Refine ghost spawning and duplication behavior.
- Expand the village with additional maps, NPCs, and dialogue branches.
- Add more environmental puzzles and clearer quest feedback.
- Improve audio, visual effects, and accessibility options.
- Package a standalone release for easier playtesting.

## Author

Created by **SeriaFan** as an Intro to Programming final project.

