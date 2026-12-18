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

## New features

**Launcher**
- Animated launcher: hover a game's name and the background fades to that game's trailer
- An info panel for each game: maker, release date, engine, the original app icon, screenshots and facts
- Each game has its own loading screen
- Heart button opens the credits (with the revive sound); gear button opens the settings
- One single exe, with all four app icons in its icon

**Settings**
- FPS unlocked or locked (30 / 60 / 120 / 144), with an FPS counter (press **F** in game)
- Fullscreen and volume
- Events: turn each game's special events (crown, sale, promo) on, off or automatic, all offline
- Overrides: lift the old phone limits, like the item drop limit and the coin, diamond and object caps
- Cheats
- A controls page showing the PC and controller controls

**In the games**
- Events and shops work offline, and in-app purchases are free (fake buying, real in-game prices)
- Custom boss face works
- Mouse, scroll wheel, drag and tap, plus full controller support with a boss-hand cursor
- Widescreen for Beat the Boss 1, with a decorative frame
- Leave buttons that take you back to the launcher (with the quit message)
- Physics and weapons matched to the phone games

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
