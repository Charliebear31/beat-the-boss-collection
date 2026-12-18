<p align="center"><img src="docs/banner.png" alt="Beat the Boss Collection"></p>

# Beat the Boss Collection

A fan-made PC port of the Beat the Boss phone games, all in one launcher. The games' code is ported from the
Android versions to Rust and plays the way it did on phone, with mouse, wheel and controller support.

> **Made with AI, and it's a recomp.** This port was made with AI (Claude). It is a recompilation of the original
> games: their Unity C# code was taken from the Android APKs and ported line by line to Rust, which runs on a small
> engine of its own. It is not a remake.

## Download

Get the latest **`Beat the Boss Collection.zip`** from the [Releases](../../releases) page, unzip it and run
`Beat the Boss Collection.exe`. It is a single file: no install needed.

## What's in it

| Game | Status |
|---|---|
| Beat the Boss 1 | Playable |
| Beat the Boss 2 | Playable |
| Beat the Boss 3 | **Still in the works** |
| Beat the Boss 4 | **Still in the works** |

- An animated launcher with a page for each game: info, screenshots, facts and trailers
- Events and shops work offline, and in-app purchases are free
- Settings for FPS (unlocked or locked), fullscreen, volume and controller controls
- Overrides (for example, no item drop limit) and cheats
- Mouse, scroll wheel, drag and tap, plus controller support

## Coming soon

Beat the Boss 3 and 4 are still being ported. After that, the collection will be ported to **PS4, Xbox 360
and Wii U**.

## Screenshots

<p>
<img src="docs/shot1_1.png" width="49%"> <img src="docs/shot1_2.png" width="49%">
<img src="docs/shot2_1.png" width="49%"> <img src="docs/shot2_2.png" width="49%">
<img src="docs/shot3_1.png" width="49%"> <img src="docs/shot4_1.png" width="49%">
</p>

## Building from source

The game code is in `core/` (Rust, built for `wasm32-wasip1`), and the PC host is in `host/` (C, SDL2 and
OpenGL). `tools/install-pc.ps1` runs the tests, builds and packs the single exe. The game data is not in
this repo: it is extracted from the original APKs.

## Credits

- **Charliebear31**: porter
- **DarkTemple32**: beta tester
- The original Beat the Boss games are by Freeplay Inc.

This is an unofficial fan project and is not affiliated with or endorsed by the original developers.
