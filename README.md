# SWF Player

Windows x64 SWF game launcher powered by the Ruffle desktop Flash emulator.

## Download the EXE

1. Open the **Actions** tab.
2. Select **Build Windows single EXE**.
3. Open the latest successful run.
4. Download the `SWFPlayer-win-x64` artifact and extract `SWFPlayer.exe`.

The build is triggered automatically whenever code is pushed to `main`. You can also start it manually with **Run workflow**.

## Features

- Open a local `.swf` file with the file picker or drag and drop.
- Keep a recent-file list.
- Launch games through the Ruffle desktop engine.
- The engine is embedded into the single-file EXE and extracted locally on first launch.
- No separate .NET runtime installation is needed on the target Windows PC.

## Compatibility

Ruffle implements Flash compatibility, but not every legacy SWF or ActionScript feature is supported. Some games may not work exactly as they did in Adobe Flash Player.

## Build

The GitHub Actions workflow uses the official Ruffle 0.8.0 Windows x64 desktop package and .NET 10 SDK to publish a self-contained single-file Windows x64 executable.

## Licenses

The launcher source is MIT licensed. Ruffle and bundled third-party components retain their respective licenses.
