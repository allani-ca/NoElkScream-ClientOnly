# No Elk Screams (Client)

This is a client-side code-mod conversion of the uploaded `No Elk Screams` content mod.

## What it does

- Loads only on the client (`Side: Client`).
- Does not require installation on a multiplayer server (`RequiredOnServer: false`).
- Uses Harmony to intercept the client world's sound playback methods.
- Suppresses playback when the sound asset identifier contains `elk`.
- Does not change server entity definitions or gameplay state.

## Important limitation

The original ZIP contains only a JSON patch that replaces `behaviorConfigs.taskai.aitasks[10].sound` in `game:entities/animal/mammal/hooved/elk-tamed.json`. It does **not** include the original vanilla value of that sound field. Therefore, this conversion cannot identify the exact sound asset from the supplied archive alone.

This first implementation filters by sound asset path containing `elk`. If the vanilla task's sound uses a generic asset name that does not contain `elk`, it will not be caught. Conversely, it will suppress any other elk-named sound asset as well. The mod logs a startup message but does not log every sound event.

## Build on Kubuntu

You need the .NET SDK and your local Vintage Story installation.

1. Find the directory containing `VintagestoryAPI.dll` and the `Lib/0Harmony.dll` file.
2. From this project directory, run:

   ```bash
   dotnet build -c Release -p:VintageStoryPath="/path/to/VintageStory"
   ```

   Alternatively, set `VINTAGE_STORY_PATH` to that directory first.

3. The build creates the staged mod at:

   `bin/Release/net8.0/package/`

4. Copy `modinfo.json` and `NoElkScreamsClient.dll` from that `package` directory into a ZIP, with both files at the ZIP root. Install that ZIP in your Vintage Story `Mods` directory.

## Why there is no prebuilt DLL here

The build environment used to prepare this project does not contain the Vintage Story game assemblies or the .NET SDK, so I could not compile or runtime-test a DLL here. The source and project file are included so it can be built against the exact assemblies installed with your game.
