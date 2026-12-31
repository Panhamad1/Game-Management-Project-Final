# Arena of Iron

**[Download game for Windows x64 (ZIP, 83.4 MB)](https://github.com/Panhamad1/Game-Management-Project-Final/releases/download/v1.0.0/Arena-of-Iron-Windows-x64.zip)** · **[Download gameplay demo (MP4, 2 min 20 sec)](https://github.com/Panhamad1/Game-Management-Project-Final/releases/download/v1.0.0/Arena-of-Iron-Demo.mp4)**

Extract the entire ZIP, open the **Arena of Iron** folder and run **Arena of Iron.exe**. Keep the data folder and DLLs beside the executable. You can play without installing Unity.

A third-person sword fighting game built in Unity for a team game development project. Survive three duels in a colosseum surrounded by a moat. Each opponent crosses a retractable bridge into the arena. Watch the entrances between rounds and keep enough room to retreat without falling into the water.

| Wave 1 · Light Gladiator | Wave 2 · Shield Bearer | Wave 3 · Arena Champion |
| --- | --- | --- |
| ![Light Gladiator approaching as the first wave begins](docs/screenshots/first-wave.png) | ![Shield Bearer advancing with sword and shield in the Wave 2 test scene](docs/screenshots/shield-bearer.png) | ![The Arena Champion preparing a heavy attack](docs/screenshots/arena-champion.png) |

## Open the project in Unity

1. Install **Unity 6000.3.8f1** through Unity Hub. For a Windows build, include Windows Build Support.
2. Clone the repository and add the folder containing `Assets`, `Packages` and `ProjectSettings` to Unity Hub.

   ~~~sh
   git clone https://github.com/Panhamad1/Game-Management-Project-Final.git
   ~~~

3. Open the project and let Unity finish importing assets and resolving packages.
4. Open [MainMenu.unity](Assets/Scenes/MainMenu.unity), enter Play mode and select **Play** to load the [arena](Assets/Scenes/Arena.unity).

To build locally, open **File → Build Profiles**, select Windows x86-64 and confirm that MainMenu and Arena are the first two enabled scenes, in that order. Choose **Build** and select an empty output folder.

## Controls

| Input | Action |
| --- | --- |
| W A S D or arrow keys | Move |
| Hold Left Shift while moving | Run |
| Left mouse button or Enter | Attack |
| Hold right mouse button | Block |
| Press right mouse button just before impact | Parry |
| Esc | Pause or resume |

## The three duels

1. **Light Gladiator** — Learn the reach of a sword swing. Step away during the wind-up or time a parry to interrupt the attack.
2. **Shield Bearer** — A raised shield protects the front. Move around the guard or strike when the opponent commits to an attack.
3. **Arena Champion** — Watch for heavy attacks and follow-up swings. Leave enough stamina to respond between attacks.

The HUD shows the current wave, enemy health, player health, stamina and guard charges. Defeat the Champion to win. Losing all health ends the run.

## Team contributions

| Git author | Work |
| --- | --- |
| Svay Monirath (SvayMonirath) | Player movement, third-person camera, sword combat, blocking and parrying |
| vanchhoeurngchao-cmyk | Colosseum layout, moat and arena environment |
| phallysovanratana | Main menu, pause menu, victory and defeat screens |
| panha | Enemy behavior, wave progression, game state and arena integration |

## Where to find the code

- [GameManager](Assets/Scripts/GameManager.cs) tracks the fight from the opening wave through victory or defeat.
- [WaveManager](Assets/Scripts/WaveManager.cs) selects an entrance and spawns each opponent. [ArenaEntrance](Assets/Scripts/ArenaEntrance.cs) coordinates the door and bridge.
- [Player](Assets/Scripts/Player) and [Combat](Assets/Scripts/Combat) contain movement, stamina, guard timing, sword hit detection and damage handling.
- [Enemies](Assets/Scripts/Enemies) contains the shared enemy behavior. [Enemy prefabs](Assets/Prefabs/Enemies) configure the individual fighters.

For isolated checks, open [PlayerTest](Assets/Scenes/PlayerTest.unity) to inspect movement and combat or [WaveTest](Assets/Scenes/WaveTest.unity) to inspect enemy progression. Use MainMenu for the full game.
