# Primal Legacy

1. Extract this ZIP anywhere you like (for example `C:\Games`). Keep the `PrimalLegacy` folder together.
2. Run `PrimalLegacyLauncher.exe`. It checks for a newer version, installs it if there is one, then starts the game.
   Press B or Esc while it checks to skip straight to the game; any other button opens its menu
   (play, check for updates, go back to the previous version).

## Steam Deck

1. In Desktop Mode, extract the ZIP, for example into `Home/Games`.
2. In Steam choose Games > Add a Non-Steam Game to My Library > Browse, show all files, and pick `PrimalLegacyLauncher.exe`.
3. Right-click it in the library > Properties: name it Primal Legacy, and under Compatibility force Proton Experimental.
4. Pictures: right-click > Manage > Set custom artwork. `ARTWORK.txt` says which picture goes where; they are all in this folder.

New versions then arrive by themselves whenever you start the game.

A controller is best. Start / Esc shows all the controls.

Your saves stay on this device and are backed up before every update. (Up to 0.3.1 the game was called Prehistoric Survival; those saves are carried over.)
The launcher uses nlohmann/json and miniz (licences in `Launcher-Licenses`).
