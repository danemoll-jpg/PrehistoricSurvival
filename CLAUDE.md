# Project Context & Rules: Primal Legacy

(Named "Prehistoric Survival" up to 0.3.1; the owner renamed it on 2026-12-24. The repositories, this folder and the C# namespace keep the old name.)
First-person survival, one animal per chapter through the history of life. Chapters now: Tiktaalik (a drying river, 375 million years ago), Thrinaxodon (dry land after the great extinction, 251 million years ago), Cimolodon, a small tree-living mammal, in Hell Creek, Montana, 66 million years ago, and Teilhardina, a tiny primate, in the hot forests of Wyoming, 56 million years ago.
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
- **Chapters:** `Core/Chapters.cs` opens them and keeps what is handed on (`legacy.json`); each has its own scene and save (`river.json`, `burrow.json`, `save.json`, `canopy.json`). First page: `Game/Title.cs`, the owner's poster with the light on the chosen animal. Saves from under the old name are copied over once.
- **River chapter:** `Editor/RiverBuilder.cs` (bed, logs, plants, animals, title page), `World/River.cs` (water level by day, pools, wallows, nest), `Player/Swimmer.cs` + `Fins.cs`, `Game/RiverRules.cs` (food, air, skin, strength 0 to 24, eggs, gifts), `Game/BigFish.cs` (Hyneria: roam, curious, hunt with a warning, draw back, strike, away; it feels only movement), `World/Shoal.cs`, `World/Crawler.cs`, shaders `Bed`, `Water`.
- **Burrower chapter:** `Editor/BurrowBuilder.cs` (land, stones, dead trees, plants), `World/Earth.cs` (the ground that can be dug: a height grid minus round bites; columns that were bitten turn into small voxel meshes; `Dig`, `Open` = way to the open air, `Deepest`, `Pack` for the save), `World/DryLand.cs` (water by day, places), `Player/Digger.cs`, `Game/BurrowRules.cs` (food, water, heat, fat 18, depth 12 units, storm, sleep, flood, gifts), `Game/Protero.cs` (the hunter), `World/BurrowAir.cs`, shader `Earth`. After changing the digging, run part `angles`: it digs at 60 angles and reports where the body gets stuck.
- **Treetops chapter:** `Editor/CanopyBuilder.cs` (ten kinds of tree as solids, set out by the hundred with three levels of detail; vines; `PerchData` = every place for the feet and every leap between trees, checked from sleeping hole to sleeping hole, a vine is hung where no way is left), `Editor/CanopyRig.cs` (animals, food, the painted moth), `World/Canopy.cs` (places, leaf cover, water, `Dry` = yellow or green forest), `World/CanopyAir.cs` (fireflies, the forest fire), `Player/Leaper.cs` (a `Climber` that picks the best landing near the view and leaps exactly there), `Game/CanopyRules.cs` (four nights, food, skills, the lost young one, fire, heat, ending), `Game/Owl.cs`, `Game/Stalker.cs` (climbing hunter on the perches; cannot cross more than 13.5 units). Stand-ins until the pictures come: `bird` for the owl, `didelphodon` for Vulpavus; `CanopyRig` takes `Art/Animals/owl` and `vulpavus` by itself once they exist. Furry animals are costly: keep them switched off until near.
- Movement must take the same time at any frame rate: needs run on the full `deltaTime`, so bodies must too (`Swimmer.Step`). Test with `-fps 14`.
- Controller first. Prompts show controller buttons when one is connected. Food models and colliders: food has no collider.
- Do not name a MonoBehaviour method `Reset` (the editor calls it when the component is added).

## Commands (Git Bash, from the repo)
- `bash Tools/u.sh WorldBuilder.Run` builds the whole scene (about 75 s; needed after cloning). `GameRig.Again` only the living things. `ProjectSetup.Build` makes `Builds/Windows/PrimalLegacy.exe`. `WorldBuilder.RiverMake` = river, title page and build (90 s); `WorldBuilder.RiverAgain` = only the living things of the river. `WorldBuilder.BurrowMake` and `BurrowAgain` do the same for the dry land, `WorldBuilder.CanopyMake` (2 minutes) and `CanopyAgain` for the treetops. `Shots.Run` takes pictures without a build.
- `bash Tools/check.sh <name> [w h] ["-part walk,leap,trunk,ground,giants,snake,sky,photos,eating,thief,bird,smell,alone,family,seasons,impact"]` plays the built game by itself, hidden and muted: pictures + `report.txt` in `local/<name>`. AUDIO PEAK and FOCUS TAKEN must be 0. River: `"-chapter river -part swim,hunt,land,hyneria,breath,rest,journey,end"`, `photos`, `views`, and `whole` (an automatic player from the first morning to the eggs; `PS_TIME=1500`). Burrower: `"-chapter burrow -part dig,eat,needs,hunter,rest,storm,flood"`, `angles`, `views`, `photos`, `whole`. Treetops: `"-chapter canopy -part leap,fall,swim,eat,young,owl,stalker,fire,heat,sleep,end"`, `perf` (what costs how much), `views`, `photos`, `whole`. First page: `"-title"`.
- `python Tools/make_audio.py` makes missing sounds. `python Tools/meshy.py balance` shows credits.
- Tests on the owner's PC: hidden, muted, one heavy job at a time, stop only processes started here by PID.

## Launcher and releases
- `Launcher/` is the launcher of the owner's game 7: The Observer (read only for us) with this game's name, art and own signing key (`Builds/PublisherPrivate/`, never print, replace or delete). `Tools/Launcher/make_art.py` makes every picture from the two posters in `SourceArt/Title`; `Build-Launcher.ps1` (and `-CoreOnly`) builds it. Raise `LauncherBuild` in `core.hpp` when it changes. Error messages: plain words that say what to do (`Plain` in `launcher.cpp`).
- `PrehistoricSurvival.exe` beside the game is `old_name.cpp`: it lets 0.3.1 installs and old shortcuts start the game. Keep it.
- Release: raise `GameVersion.cs` (Build only goes up), build, `make_release.py --game Builds/Next --out Builds/Releases/<ver> --notes "..."`, `Test-LauncherUpdate.py --starter <older starter zip> --out <new folder>`, `Publish-LauncherRelease.py <dir> --publish --confirm-repository danemoll-jpg/PrehistoricSurvival-releases`.
- Launcher tests run on the hidden desktop only (an error box once appeared on the owner's screen).

## Where things stand
See `TODO.md`.

## Building while Dan may be playing
`PS_BUILD=Builds/Next` in front of `Tools/u.sh` and `Tools/check.sh` builds and tests in another folder. Look first whether PrimalLegacy.exe or PrehistoricSurvival.exe is running (never stop it); copy Next over Builds/Windows only when it is closed. A model made in mid-turn: `Tools/Blender/straighten.py` before `rig.py`.
