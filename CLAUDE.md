# Project Context & Rules: Prehistoric Survival

First-person survival as Cimolodon, a small tree-living mammal, in Hell Creek, Montana, 66 million years ago.
Realistic look, broadly true to the fossils, liberties allowed (no fossil shows tree nests or food stores; that is our guess).

## Tech Stack
- Unity 6000.6.1f1, URP 17 (Forward+, render graph), Input System only, linear colour, Windows + Steam Deck (Proton).
- Blender 3.6 by script (`Tools/Blender`), Meshy for image-to-3D only, ElevenLabs for sounds. Keys only from the environment; never in the repo, logs or chat. The repo is public.
- **Art rule (owner):** no concept pictures through Meshy. Write a prompt in `Docs/MODELS-NEEDED.md`, one separate block per picture, each complete by itself (never shared notes above them); the owner has the picture made; Meshy credits are for 3D models only (`Tools/meshy.py` refuses pictures).

## Code Style & Architecture
- 1 unit = 10 cm. Home tree at the origin, hollow 12 m up, opening towards +z where the sun rises.
- The forest is made by code: `Editor/WorldBuilder.cs` (shapes as distance fields, `Solid.cs`), leaves as cards, sky light baked per vertex (COLOR.a = share of sky seen). Meshes and materials go to `Assets/_Project/Generated` (not committed, rebuilt).
- `Editor/GameRig.cs` puts in everything alive, the food, rules and screen. `Editor/ProjectSetup.cs` = settings and build.
- Animals have no recorded animation: `Scripts/World/Animal.cs` plants the feet by raycast and bends the legs; the snake is a tube along a track (`Snake.cs`). Model must be child 0 and face +z.
- `Climber.cs` walks on any surface; `Paws.cs` = your forepaws cut from the mammal model; `Survival.cs` = rules and save; `Daylight.cs` = everything about time of day and light; `Mist.shader` = mist and light shafts.
- The chapter: `Chapter.cs` (second half of `Survival`: seasons, young, traits, ending), `Impact.cs` (the last day by its clock `T`), `Seasons.cs` (what the season does to the picture). Shader globals `_PsSeason` (autumn, frost, leaves gone, burnt) and `_PsSeason2` (spring, the year after). Particle colours are cut off at 1: brightness of fire is in `Mote.shader`.
- No saving during the last day; dying then starts that day again.
- Controller first. Prompts show controller buttons when one is connected. Food models and colliders: food has no collider.
- Do not name a MonoBehaviour method `Reset` (the editor calls it when the component is added).

## Commands (Git Bash, from the repo)
- `bash Tools/u.sh WorldBuilder.Run` builds the whole scene (about 75 s; needed after cloning). `GameRig.Again` only the living things. `ProjectSetup.Build` makes `Builds/Windows/PrehistoricSurvival.exe`. `Shots.Run` takes pictures without a build.
- `bash Tools/check.sh <name> [w h] ["-part walk,leap,trunk,ground,giants,snake,sky,photos,eating,thief,bird,smell,alone,family,seasons,impact"]` plays the built game by itself, hidden and muted: pictures + `report.txt` in `local/<name>`. AUDIO PEAK and FOCUS TAKEN must be 0.
- `python Tools/make_audio.py` makes missing sounds. `python Tools/meshy.py balance` shows credits.
- Tests on the owner's PC: hidden, muted, one heavy job at a time, stop only processes started here by PID.

## Where things stand
See `TODO.md`.

## Building while Dan may be playing
`PS_BUILD=Builds/Next` in front of `Tools/u.sh` and `Tools/check.sh` builds and tests in another folder. Look first whether PrehistoricSurvival.exe is running (never stop it); copy Next over Builds/Windows only when it is closed. A model made in mid-turn: `Tools/Blender/straighten.py` before `rig.py`.
