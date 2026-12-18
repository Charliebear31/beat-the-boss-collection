# Beat the Boss Collection Edition -> PC + Wii U

Started 2026-12-10. One app with a game-select menu that runs Beat the Boss 1, 2, 3 and 4 (Game Hive).
User's packages: `Desktop\beattheboss1.apk`, `Desktop\BeattheBoss2.xapk`, `Desktop\beattheboss3.apk`,
`Desktop\BeattheBoss4.xapk`. Extracted (untrusted data, never run anything from it) to `btb\extract\btb1..4`.

## What each package is

| Game | Package / version | Unity | Scripting | Signer | Code |
|---|---|---|---|---|---|
| BTB1 | com.gamehivecorp.kicktheboss.android 2.64 (vc 25) | 4.0.1f2 | Mono, armv7 | Game Hive (CN=Chris Doan, 2012) | C# DLLs |
| BTB2 | com.gamehivecorp.kicktheboss2 2.8.0 (vc 38) + main.38 OBB (33 MB) | 4.5.5f1 | Mono, armv7 | Game Hive (CN=Steven Wang, 2012) | C# DLLs |
| BTB3 | com.gamehivecorp.beattheboss3r 2.0.3 (vc 23) | 2017.4.4f1 | Mono, armv7 | **Android public test key (re-signed)** | C# DLLs |
| BTB4 | com.gamehivecorp.beattheboss4 1.7.8 (vc 62), base + arm64 split | **6000.0.62f1** | **IL2CPP, arm64 only** | Game Hive Corp. (CN=Mark, 2015) + Play source stamp | native only |

Notes:
- BTB2 is the regular version, not the 17+ (`kicktheboss2r`), and is 2.8.0, not 2.9.x.
- BTB3 is the 17+ package (`beattheboss3r`). It is signed with the public AOSP test key (META-INF "Created-By: 1.0
  (Android SignApk)"), so a third party re-signed it and it may be modded (e.g. unlimited money). A clean
  copy from the user would be better; until then treat its Assembly-CSharp as possibly edited.
- BTB4 ships only the arm64-v8a split. IL2CPP metadata v31, not encrypted: 75 images, 12,734 types, 92,283 methods
  (83,834 with code). libil2cpp.so 60.8 MB, libunity.so 20.9 MB. SDKs: AppLovin, Facebook Audience Network,
  Unity Services, Firebase, Play Billing (all to be stubbed).

## Decompiled C# (ilspycmd, buildtools\ilspy, DOTNET_ROOT=buildtools\dotnet-sdk)
`btb\src\btbN\Assembly-CSharp[-firstpass]\`.
- BTB1: 64.8k + 7.1k lines. Big files: HUD, GameController, WeaponController, BossController, PlaySceneController;
  UI = EZ GUI (UIManager/UIScrollList/SpriteText/SpriteRoot) + tk2d.
- BTB2: 122k + 4.9k lines. GameModel, BossScript, HUD, Narrator, FontModel, PlayScene; iTween, EZ GUI, tk2d, AdsHandler.
- BTB3: 219k + 16k lines, but ~60k+ is BouncyCastle/BestHTTP (networking, drop). Game: BossScript, MainMenuScript,
  BossModel, ObjectiveModel, Narrator, FontModel, GHTool; EZ GUI again.
- BTB2 and BTB3 share a lot (GameModel/BossScript/Narrator/FontModel naming), and all three share EZ GUI, so
  the UnityEngine subset and EZ GUI are ported once and used by all three.

## Route (proposed, needs user OK for BTB4)
BTB1-3: same as Juice Galaxy (juice/NOTES.md), the most finished Unity route here:
- Port each game's real C# by hand, class by class with the same names (rules like ben/port/PORTING.md: no
  stand-ins, `// PORT:` on every deviation), onto a shared UnityEngine-subset engine.
- Reuse Juice's engine/host: Rust core -> wasm32-wasip1 -> wasm2c -> GX2 host on Wii U, SDL2+GL host on PC.
  Physics (boss ragdoll, thrown weapons) on Rapier like Juice.
- Assets via AssetRipper (buildtools\assetripper; needs user OK to run, as with Juice).
- Record the original's behaviour per rea-games (deterministic clock + RNG tape), verify the port case by case.
  Recording the originals needs them running: an Android emulator/device with the user's APKs.

BTB4 (no C# exists, only arm64 machine code). Options:
1. Recompile arm64 libil2cpp + libunity like Subway Surfers (sub/), but sub's recompiler is armv7-only and still at M0,
   and Unity 6 needs GLES3/Vulkan. Biggest job by far.
2. Get the armeabi-v7a split from the user, then it is the same job as Subway Surfers (shared recompiler).
3. Rebuild BTB4's C# from the IL2CPP code (method names/fields from metadata, bodies from decompiled arm64)
   and port that like BTB1-3. Function by function from the binary, so still the real logic, but slow.
Unity 6 asset files (UnityFS data.unity3d) are read by current AssetRipper.

## Collection shell
BUILT 2026-12-16 (core/src/collection): the default boot (no -boot) is the launcher.
- launcher.rs: Joe's office (BTB1 officeJoe.png) backdrop, the four APK app icons on bobbing cards, BTB3/BTB4
  greyed with a COMING SOON ribbon (they shake when picked), event switches under BTB1/BTB2. Picking plays
  BTB2's "complete" sound (LevelUpPanel.levelUpSound = soundGetItem.mp3; user: "not the coin sound"), the card
  zooms, fade to black, then jg_tick returns collection::SWITCH + n. Mouse/touch hover+click, pad d-pad/stick +
  A, B/Escape quits. Drawn via engine::graphics::set_screen_hook in a 1280x720 canvas (UNLIT_COLOR quads).
- Game switch: host/jg_core.c jg_core_reboot() = OnApplicationQuit, wasm2c_btb_free, gfx_reset, a fresh core
  with JG_BOOT=launcher|btb1|btb2 (every static clean, like a new app launch; Wii U host must do the same).
  A game's Application.Quit (Escape = Android back: BTB1 quits at once, BTB2 asks first) returns to the launcher.
- events.rs: /save/collection.txt `key=auto|on|off` for btb1.sale, btb1.crown, btb2.promo, btb2.crown; the
  gh_server.rs sale/promotion windows and crown_due read it (AUTO = real calendar, ON = now / every login,
  OFF = never).
- Art: tools/make-launcher-art.ps1 -> data/launcher (copies game art, renders labels with System.Drawing).
- Install: one `Beat the Boss Collection.bat` (log out\collection-log.txt) replaced the two per-game .bat files.
- Layout (user requests 2026-12-16): game logos (cut from the user's cover art, tools/make-covers.ps1) in a
  list on the left; the hovered game's background (user's ad art, btb\art\btbN_bg.png) fills the screen and
  cross-fades (0.5 s). Gear bottom-left = Settings panel (collection/settings.rs): FPS limit unlocked/30/60/
  120/144 + fullscreen (host reads jg_host_settings each frame), FPS counter, volume (scales jg_audio_mix).
- Later the same day: gear bottom-RIGHT is BTB2's own hudMenuOptionButton (art\btb2_gear.png); EVENTS
  moved into the settings panel; no hint lines. Hover uses input::cursor_screen (mousePosition only moves
  with the touch). Ads fitted whole (1920x1080, edge-stretched). Labels/panels rendered 2x (HiRes).
  Info panel slides in from the right for the hovered game: logo, screenshots (BTB1/2 taken from the
  ports, BTB3/4 the user's), maker / year / engine (years: Kotaku, RAWG, Glitchwave), description.
  Picking a game shows its own Unity splash (APK assets/bin/Data/splash.png, Center scaling) while the
  new core loads.
- Logos 1-3 redrawn in BTB4's style (make-covers.ps1 Polish: traced shapes, BTB4 gradients, clean outline).
  Info panel shows each APK's original app icon (iconapkN). Splash fills the screen.
- Exit: BTB1 LEAVE button on the right side frame (collection/leave.rs); BTB2 exit button = the user's EXIT
  sign (art\exit_sign.png) drawn over the Options panel next to its title (collection/exit_sign.rs, placed
  by projecting PanelTitle / CloseOptionButton through the HUD camera; option_panel_script.rs start). Both call
  collection::request_exit -> the game's quit question: BTB2 its own "Save and exit game?" alert
  (GameModel.Update, as the Android back key); BTB1 has none, so its alert panel with BTB2's wording
  (GameController.update); yes -> Application.Quit -> launcher (OnApplicationQuit saves).
- EVENTS button (user request): the event switches live in a pop-up panel (all four games, BTB3/4 coming
  soon), not under the cards. BTB1 icon = user-supplied 512px art\btb1_icon.png.
- FPS: PC host is unlocked by default (no 60 cap, no vsync; `-fps60` restores the phones' cap). Audio is
  filled by wall clock, so it is fine at any rate. collection/fps.rs: F toggles a top-left counter, kept
  as `show_fps` in collection.txt. User's PC 2026-12-16: BTB2 ~2.8 ms/frame = ~350 fps.
- Settings / Special Events panels restyled as BTB2's Objectives panel (user request 2026-12-16), from BTB2's
  own pieces: ObjectivePanel frame sprites (atlas0_1.png, tinted 0.81,1,0.20), objectivePanelBar row plates,
  objectiveCloseButton (top-right close gear), EZ GUI bitmap fonts via tools\bmfont.ps1 (Myriad titles/rows,
  Calibri values). Art: make-launcher-art.ps1 (set_*, setv_*, evs_*); code: launcher.rs panel_frame/settings_row.
- BTB2 custom boss photo on PC (user request "make sure this works with pc camera"): GHPlugin
  GetCameraPhotoPath / GetPhotoAlbumPath set a request (jg_photo_request); the PC host (host\pc\photo_win.c)
  opens the webcam (Media Foundation, preview window: click/Space takes, Esc cancels, mirrored) or a file
  picker (WIC decode, max 1024 px), writes <root>\save\collection_photo.img (PNG) and answers jg_photo_done
  -> GHPluginHandler cameraPhoto/photoChooser Succeeded (or Failed) events, as the Java plugin did. Not in
  scripted/-hide runs (answers "cancelled"). Wii U: no host side yet (request is never answered there).
- Info panel release dates are month/year numbers (02/2012 etc.).
- Engine fix 2026-12-16 (user play test, Haunted House coffin): transparent SkinnedMeshRenderers now sort with
  the camera's other transparent renderers (render.rs Tr::Skinned) instead of always drawing last; the BTB2
  boss (skinned) was drawn over the coffin lid closing on him. Joint breaks are now logged ("joint break:
  ...") and the High School trash can logs "trash can: boss head in / out", to check "boss doesn't stay in
  the trash can" from the user's next play log.
- Fixes 2026-12-17 (custom face + sweep): the custom boss face is a Unity built-in Plane (fileID 10209), which
  builtin_mesh did not know, so the face quad never drew; 10206/10208/10209 now map to primitive_mesh, and the
  Plane's uvs follow Unity's (0,0 at +X+Z). BossCustomMask is read with real pixels
  (compat_q18::resources_load_texture_readable + assets::texture_rgba) so the face gets its cut-out.
  BossCustomFaceScript.ConvertToTexture ported (reloads CustomBoss.png), compat_q5::file_exists is real (custom
  costume boss), the custom boss rename uses the real keyboard (was "no keyboard"), Etcetera LoadImage
  ported, dropped gun clips get a fitted capsule (were radius 0.5 height 2), BTB1 fav-bar buttons a fitted
  sphere. Left as in the original: EZ GUI's self-recursive DetargetOnDisable / Script / Copy (never called),
  "Office is not found in StageID" (data row the APK also skips).
- Engine fix 2026-12-17: scene::destroy_now runs a GameObject's own OnDestroy before destroying its children
  (Unity's order). Custom boss "Play" spawns the BossCustom carrier, which switches to the costume boss and in
  OnDestroy moves its CustomFace child onto the new boss's head; children-first destroyed the face first.
- Engine fix 2026-12-17 (trash can): Unity 4 / PhysX 2.8 joint breakForce/breakTorque are per-step impulse
  limits (NxJoint::setBreakable), not forces. sim Settings.break_limits_are_impulses (on when the
  DynamicsManager has m_SleepVelocity, i.e. BTB1/BTB2) makes joints::post_step compare force*dt. The user's
  log showed the can joint (limit 300) breaking at 313-364 N under Mo Hoodie's own weight; the witch cauldron
  holds the boss with limit 10, which only works as an impulse.

User requirement (2026-12-10): launching the collection opens a game select where any of the four can be
picked, and it must look really cool and animated, made from all four games' own assets (bosses, weapons,
offices/stages, logos, sounds, music). Original launcher code (not a port), built on the same engine once
the games' packs load; each game keeps its own save. Controls per
console: GamePad touch = finger, sticks/buttons for menus (see ports-play-like-pc-controls-per-console memory).

## BTB1 Unity API use vs the Juice engine (juice/core/src/engine), 2026-12-10
Counted in btb/src/btb1 (uses): Vector3 2250, GameObject 1528, Random 329, Quaternion 283, StartCoroutine 229,
tk2dSprite 179, Instantiate 167, UIButton 166 (EZ GUI), Collider 106, AddForce 98, BoxCollider 83, FixedJoint 75,
OnCollisionEnter 68, Rigidbody 64, ParticleEmitter 35, MeshCollider 28, Raycast 24, AddExplosionForce 24,
SpringJoint 7, ConfigurableJoint 8, HingeJoint 1, Animation 7, PlayerPrefs 4.
Already in the Juice engine: scene/GameObject/Transform, Rigidbody + all five joint types (physics/joints.rs),
AddExplosionForce (PhysX formula), raycasts, coroutines, legacy Animation/AnimationState, AudioSource,
dynamic Mesh (set_vertices), PlayerPrefs-style saves, System.Random (random.rs).
Gaps to add:
- **Legacy particles** (ParticleEmitter/ParticleAnimator, Unity 4): weapon effects (Minigun, Storm, Launcher,
  AnnoyingWife, Skull, Piranha, Slash). Juice has only Shuriken (particles.rs).
- **Unity 4 PhysX 2.8 behaviour**: Juice matches PhysX 3/4 defaults; check gravity/sleep/solver iteration defaults
  from BTB1's PhysicsManager asset.
- **tk2d + EZ GUI** are C# scripts in Assembly-CSharp: they get ported as game code (dynamic meshes + atlases),
  not as engine features. Shared by BTB1-3.
- Not needed: IMGUI (GUI/GUILayout only in SDK demo screens and the AnimParams dev tool), AndroidJavaObject
  (ad/analytics SDKs: Tapjoy, SponsorPay, Flurry, PlayHaven, ChartBoost, Kiip, Aarki, IAB -> stub as absent).
- **WWW in GameController** (all to gamehivegames.com, long dead): LoadGHServerVariablesEnum (ktb_vars.php),
  UpdatePlayerInfoEnum (PlayerLogin.php), CheckForCrownBossIEnum, UpdatePlayerLastRatedVersion, Storm8/PocketGems
  clicks, Aarki balance. Port them with WWW returning a network error, so the game takes its own offline path.
  Check what CheckForCrownBoss and the server vars gate (crown boss reward, prices?) before deciding.

## BTB1 asset export (AssetRipper 2.0.0 headless, user approved 2026-12-10)
`btb\work\btb1\export\ExportedProject`: one scene (PlayScene.unity); almost everything is loaded by path from
Resources: prefabs 601, audio 174, officespritecollections 24 (tk2d), particleeffects 2, documents 8
(BossText, Hints, Localization, StoreInfo, WeaponInfo, WoundInfo, objectives, misc .txt = game tables).
Also 248 materials, 256 textures, 74 meshes, 18 PhysicMaterials, 16 shaders, 9 EZ GUI font .txt.
Physics (DynamicsManager.asset): gravity y=-13, bounce threshold 2, sleep vel 0.15 / ang 0.14,
max angular velocity 1000, solver iterations 10, raycasts hit triggers, custom layer collision matrix.
Command used: start `AssetRipper.GUI.Free.exe --headless --port 8765`, POST /LoadFolder
path=btb\extract\btb1\assets\bin\Data, POST /Export/UnityProject path=btb\work\btb1\export.

## BTB2 asset export (2026-12-10, same AssetRipper recipe)
BTB2 is a split APK: most data lives in the OBB (a zip). extract\btb2\obb_x = OBB unzipped,
extract\btb2\data_merged = OBB assets\bin\Data + APK assets\bin\Data (APK files win), 1649 files / 190 MB.
Export: `btb\work\btb2\export\ExportedProject`: one scene PlayScene.unity, 2602 files under Resources.

## BTB2 pipeline + port (2026-12-10)
- Pack: `btbconv --project work\btb2\export\ExportedProject --out run\data --pak btb2.pak --unity4` (1990 entries,
  43 MB, 0 unresolved refs).
- skelgen needs a reference set with the 2.0.0.0 .NET libraries (BTB2 ships mscorlib/System 2.0.5.0 with another key,
  but UnityEngine.dll references 2.0.0.0): wip\managed-btb2 = BTB2's DLLs + mscorlib/System from
  C:\Windows\Microsoft.NET\Framework\v2.0.50727 + System.Core 3.5 from Reference Assemblies. Command:
  `tools\skelgen\bin\out\skelgen.exe gen --mod btb2 --src src\btb2 --out wip\skelgen\btb2 --managed wip\managed-btb2
  --engine core\src\engine --export work\btb2\export\ExportedProject\Assets` -> copied to core\src\btb2.
  Decompile fixes: src\btb2\Assembly-UnityScript-firstpass decompiled (ilspycmd; SM_* effect scripts,
  destroyThisTimed), `virtual` removed from 32 explicit interface implementations. Remaining 51 C# errors are
  ILSpy artifacts (explicit getters as methods, UnityScript helpers, `ref` locals in iterators); porters handle them.
  tk2dSpriteCollectionSize has a static `Default()` -> generated code calls `<T as Default>::default()`.
- Boot: `-boot btb2` (lib.rs); each game now registers its scripts in its own boot (BTB1 and BTB2 share script
  names). Native: env BTB2_PAK. First boot: PlayScene loads (283 objects), all scripts todo_port.
- Port workflow wf_9cbf8451-2d1 (script btb2-port-wf_9cbf8451-2d1.js in the session's workflows\scripts): 24 batches
  q1..q24 (wip\batches-btb2.json, 8,968 bodies) + btb2-engine job (Shuriken/joints/lights/LineRenderer etc.,
  shaders, messages.rs, gh_server.rs = KTB2 events), each reviewed. Copies wip\port-qN\core,
  wip\port-btb2-engine. wip\btb2-reuse.txt: 109 files with C# identical to BTB1 (reuse BTB1's port), 130 changed.
  Merge after: each batch's files + compat_qN.rs (+ its mod.rs line), engine job's engine/, btb2 unity_compat,
  gh_server, messages, mod.rs boot part, host glsl/shader files, converter.
  Old BTB1 batch build caches (wip\port-p*\target) deleted to free 13 GB.
- 2026-12-11: workflow DONE (50 agents, 0 errors; every batch 0 todo_port, cargo check green, reviews
  "faithful"; full results in wip\btb2-port-results.json). MERGED into btb\core (backup of the pre-merge tree:
  wip\pre-merge-btb2 = core-src, host, converter-src): 843 files = each batch's owned files + compat_q1..q24.rs;
  engine job's 10 engine files (assets, builtin, curves, input, legacy_particles, lines, particles, render,
  shader_table, uyaml), host shaders.h/shaders_game.h/glsl 62-66/lib_unity.glsl, converter main.rs, btb2
  gh_server.rs/messages.rs/unity_compat.rs/mod.rs (+ the 24 compat lines). q16_merge_shim.rs NOT merged (says so).
  BTB1 files kept from main (newer). sim.rs/scene.rs/joints.rs/main_pc.c were identical (engine job had synced
  them). cargo check wasm: 0 errors first try; cargo test --lib 118/118. btb2.pak rebuilt with the new converter
  (--unity4; 80840 refs, 0 unresolved, 1 unknown script 9b84747e... x1).
  BTB1 RECHECK NEEDED (engine job): Unity 4 Shuriken loading now reads BTB1's 45 particle systems properly
  (they had radius 0 / no rate / colours 0 before), AnnoyingWife's ConstantForce now pushes (y=17 per step),
  shader 62 Diffuse uses real lights/ambient (same colour for PlayScene). Engine shader ids moved 64..66 ->
  96..98: rebuild any Wii U host from shaders.h.
  Open cross-file notes from the batches (wip\btb2-port-results.json "cross_file_changes_needed"): base-class
  bodies are copied into several compat_qN files (Rust traits cannot call an overridden default) - dedupe later,
  like BTB1's compat_p1..p3.

## 2026-12-17 launcher + BTB2 checks
- Settings panel gap: make-launcher-art.ps1 starts the yellow body halfway up the header piece (the old
  set_panel.png showed the background through a strip under the header). install-pc.ps1 got `-PackOnly`
  (data-only change: repack the last btbpc.exe, no tests/build).
- BTB4 the same: "Beat the Boss 4 Trailer - Game Hive (1080p).mp4" (28 s) -> trailer4.*, art4_pic1..7 (the
  user's 7 store shots, already 16:9). BTB2 has no trailer yet (art2 only).
- BTB1 and BTB3 hover backgrounds (user requests): trailer first, then the ad + pictures cross-fading (4 s
  hold, 1 s fade); launcher.rs TRAILERS / GAME_PICS. BTB3: "Beat the Boss 3 Trailer - Game Hive (1080p).mp4"
  (30 s) -> trailer3.mjpg/.mp3 (same ffmpeg line + crop to 854x480), art3_pic1..4 (pic1 = the 1024x500 banner,
  padded with 0xE9E9EB instead of cropped so the logo is not cut). Data: `ffmpeg -i "Kick the Boss - Official Trailer - Game Hive (720p).mp4" -an -vf
  "fps=24,scale=854:480:flags=lanczos" -q:v 6 -f mjpeg launcher\trailer1.mjpg` (29 MB) + `-vn -b:a 128k
  trailer1.mp3`; ffmpeg = buildtools\msys64\ucrt64\bin. Pictures = the user's 3 screenshots, cropped to 1280x720.
  launcher.rs Trailer: frames split at JPEG SOI, decoded one at a time (video clock = the sound's time), sound at
  the launcher volume; restarts on every new hover of BTB1, stops when another game's background or a pick.
- BTB2 Fruit Ninja kill ("ultra slash", after 8 kills at level 15+): btb2_probe PROBE_FN=<frame> arms it ->
  triggers, FruitNinja weapon selected, timeScale 0.25, swipes register (combo 17). Working.
- BTB2 new save: btb2_probe PROBE_FIND="60;WhatsNew|Bubble" on an empty BTB_SAVE_DIR -> intro tutorial
  bubble from 0.5 s, WhatsNewPanel (+ item grid) at 2 s, as in GameModel.Awake. "15 is not found in
  GHConst.NarratorMessageID" also happens in the APK (GetEnum matches names only).
- BTB2 trailer: "Space Station - Beat The Boss 2 V 1.6 - Game Hive (480p).mp4" (67 s) -> trailer2.* (65 MB
  mjpg), art2_pic1..5 (pic2 = the 1024x500 banner padded white). Switching names now fades the old trailer's
  sound out and the new one's in over the 0.5 s background cross-fade (St::tr_vol); the old video keeps
  running while it fades.
- IAP prices checked: BTB2 shows SaveFile savedIAPFormattedPrice ($0.99..$99.99, same in the port and the
  user's saves); BTB1 shows "$" + StoreInfo.txt "Cost In Real Money" (0.99/4.99/9.99/19.99) for Coin1-4 /
  Diamond1-4. Fake buys go through the games' own approve paths (same amounts as the APKs).
- Settings panel is a scrolling list (5 rows shown, wheel / scroll bar drag / pad auto-scroll): + GAME
  OVERRIDES, CHEATS, CREDITS (credits: "Ported by Charliebear31", the user's credit name). collection/options.rs:
  collection.txt keys btb1.objects (WeaponController MAX_BULLET/PROJECTILE 30/50 -> 1000), btb2.objects
  (WeaponManagerHandler 50/15/100 -> 1000), btb2.drops (PlayScene.MAX_DROP_ITEMS 50 -> 1000), btbN.coins /
  btbN.diamonds (topped up to 9,999,999 every frame). Read at game boot. BTB2 PlayerInfo dropItemTimer /
  dropItemKillCounter are written but never gate anything in the APK (dead code).
- BTB1 drag physics (user: "too bouncy ... weapons start moving crazy" when shaken): GHDraggableObject's
  SpringJoint (3000 x mass, damper 0) is now a critically damped locked axis (joints.rs, springs with
  (w h)^2 >= 1 only; boss limbs 0.34 / HUD wall 0.13 keep the force motor). btb1_probe PROBE_SHAKE=
  "start,frames,-1,0,amp,period" grabs the spawned weapon (PROBE_WEAPON) and shakes it; PROBE_DRAGMODE=motor
  = old model (club flung to 40 m/s, 1.5 m past the finger; now ~12 m/s and settles).
- Info panel: 4th line "FIRST ON", and the description cycles with per-game FACT cards every 6 s
  (make-launcher-art.ps1 $facts; numbers from each game's documents tables). User: header says "FACT",
  not "crazy facts". FIRST ON line removed again (user). Info panel = BTB2 frame (New-Btb2Panel -NoHeader).
- Controller in the games (2026-12-17): engine/input.rs hand cursor (left stick, right stick fast, A = touch,
  B = Escape key, LT/RT = wheel, cursor = mouse position for hover) + collection/pad.rs (cursor art = Joe's hand,
  pad_cursor*.png; X/Y/LB/RB tap the game's own buttons by PlayScene object name, Start = quit question).
  PC pads now map by name (Xbox A = A). Settings > Controls panel lists PC and controller controls.
  Shortcut object names are unverified: watch the log for "pad: no visible button".
- BTB3 reuse pass: 37 files copied from BTB2/BTB1 ports (scratchpad reuse-btb3.ps1 / revert-broken.ps1); the
  59 that need btb1/btb2 compat_* helpers were reverted to skeletons.

## BTB3 groundwork (2026-12-17, user: "start making btb3 working, dont use a ton of usage")
- Export: AssetRipper headless (scratchpad ar-btb3.ps1, port 8766) of extract\btb3\assets\bin\Data ->
  `work\btb3\export\ExportedProject` (8339 files; scenes LoadingScene, PlayScene).
- Pack: `btbconv --project work\btb3\export\ExportedProject --out run\data --pak btb3.pak` (no --unity4; run after
  env.ps1 or it exits 0xC0000135). 2654 entries, 52 MB; 153 unresolved refs = built-ins e000 10101/10102, f000 102.
- Skeletons: skelgen got `--skip <folder prefixes>` (compiled for binding, no Rust emitted). Command:
  `skelgen gen --mod btb3 --src src\btb3 --out wip\skelgen\btb3 --managed extract\btb3\assets\bin\Data\Managed
  --engine core\src\engine --export work\btb3\export\ExportedProject\Assets --skip Assembly-CSharp\BestHTTP,
  Assembly-CSharp\Org.BouncyCastle,Assembly-CSharp\GameAnalyticsSDK,Assembly-CSharp\UTNotifications`
  (BTB3's own Managed works as the reference set: mscorlib 2.0.0.0). 282 C# errors (ILSpy artifacts), 820 modules,
  7727 todo_port bodies. Copied to core\src\btb3 + boot (`-boot btb3`, env BTB3_PAK natively); lib.rs wired.
  Hand fixes: IUIText property setter -> set_color_1 (clashed with SetColor), PIx2 consts = 6.2831855,
  tk2dSpriteCollectionSize `<Self as Default>`. cargo check wasm green.
- Reuse: of 705 top-level C# files, 133 identical to BTB2, 8 identical to BTB1, 227 changed, 337 new (48.7k lines;
  biggest iTween, MainMenuScript, BossModel, ObjectiveModel, LWFObject, AdsModel, WeaponModel, scratch cards, IAP).
- Network: WebModel (api.beattheboss3.com) / ServerAPI (btb-iap) answered locally; MockBackend.cs is Game Hive's own
  offline backend. BestHTTP/BouncyCastle/GameAnalytics/UTNotifications get no port (callers stubbed, `// PORT:`).
- Next: port the bodies (copy the 141 identical files' bodies from btb1/btb2, then the changed/new ones), launcher
  BTB3 card from "coming soon" to playable once it boots.

## Events (user requirement 2026-12-10: "get all the events in the game working again")
BTB1's events were server driven (gamehivegames.com/KTB/Android/, dead). What the server switched:
- `ServerVars/ktb_vars.php` (LoadGHServerVariablesEnum): weapon **sales** (salesBeginTime/EndTime,
  onSaleItemIndex/Type/PercentageN, minWeaponOnSaleCount -> LoadOnSaleItems), **daily reward** amounts
  (dailyRewardCoinBase/Increment), announcements (hoursToShowAnnouncement), firstDiamondReward,
  dieCountToShowDiamond, doUnrealisticOuch(Female), isOfficeJerkAvailable, plus ad-network rates (drop).
- `CheckForCrownBoss.php` (CheckForCrownBossIEnum): **crown boss**, server says the boss wears a crown worth
  DiamondRewardAmount/CoinRewardAmount (BossController.SetHasCrown); also a local 300/200 crown at BossController:264.
- `PlayerLogin.php` (UpdatePlayerInfoEnum): player record.
- Holiday content (Vampire Joe + Halloween office deco, Valentine weapons) is NOT server gated: it is a costume
  and a weapon bought in the store, so it works once the store/costumes are ported.
BTB2 2.8.0 server (`kicktheboss2.com/KTB2/Android/`, ServerHandler.cs): GetServerUTCTime.php,
ServerVars/KTB2_Vars[_<appVersion>|_Test].php, PlayerLogin.php, LogCustomerService.php, UpdateToken.php,
UpdateLastRatedVersion.php, FlurryGetRewards.php, IAP verify (drop). Stage asset streaming (S3 bucket
KTB2_AssetStream, still exists but private) is unused in 2.8.0: InitStageBundleMaps() is empty, all stages ship in the OBB.
BTB3 server: `api.beattheboss3.com` (WebModel) + `btb-iap.appspot.com` (ServerAPI). Game Hive's own
MockBackend.cs answers /account/create, /account/sync, /time offline; reuse it for those.

Wayback Machine check (user approved archive.org, 2026-12-10): CDX search was down (503/504), so each
endpoint was probed directly with `web/2016id_/<url>`. None of the event endpoints are archived (BTB1
ktb_vars/CheckForCrownBoss, BTB2 KTB2_Vars*, GetServerUTCTime, api.beattheboss3.com, btb-iap). Only the
homepages are (gamehivegames.com = "Hello World", kicktheboss2.com = 403 page). Retry the CDX listing
(`cdx/search/cdx?url=kicktheboss2.com/*`) once it is back up, in case other paths were saved.
So event values must be rebuilt from the games' own code and tables.

Plan: the port's WWW answers these URLs from a built-in local "Game Hive server" (no network), returning the
same JSON shape. Best source for the values = archived real replies (Wayback Machine, needs the user's OK to
use archive.org); otherwise a schedule built from the game's own tables (StoreInfo/WeaponInfo), marked
`// PORT:` as reconstructed. Same job for BTB2-4 (BTB3 has BestHTTP calls, BTB4 Unity Services/remote config).

## User rule: PC first (2026-12-10)
All four games are ported and working on PC before any Wii U work (no Wii U builds, Cemu runs or GX2 host
changes until then). The wasm2c route stays so the Wii U step later reuses the same core.

## Layout
- `btb/core` = crate `btb_core`. `src/engine` forked from juice/core/src/engine on 2026-12-10 (self-contained:
  only engine + its own info!/warn!/error! macros). `src/btb1/` = BTB1 ports (`registry.rs` = script registry).
  Host entry points keep Juice's `jg_*` names so Juice's PC host can be reused.
- `btb/tools/env.ps1` = copy of juice's (finds buildtools by walking up).

## Pipeline (2026-12-10, all forked from juice/, PC only)
- `tools/build-pc.ps1` -> core (wasm32-wasip1) -> wasm2c (`gen/btb*.c`, module `btb`) -> `build-pc/btbpc.exe`
  (host = juice host/pc + jg_core.c, names juice->btb; core keeps the `jg_*` exports and reads JG_BOOT).
  Run: `build-pc\btbpc.exe run [-frames N -every N -out dir] -boot "btb1;noscripts;camlog"`.
- `converter/` (btbconv): `btbconv --project <export>\ExportedProject --out run\data --pak btb1.pak --unity4`.
  Unity 4 changes: scenes listed by path in EditorBuildSettings; built-ins under the e000 guid
  (7 Diffuse, 200 Particles/Additive, 202 Additive (Soft), 203 Alpha Blended, 10101 GUI/Text Shader,
  10301 Default-Particle -> Alpha Blended Premultiply + Default-Particle texture, 10302 Default-Diffuse).
- Engine fix: Unity 4 GameObjects list components as `- <classID>: {fileID}` (assets.rs `component_ref`).
- Shaders: `host/glsl/50..62_*.glsl` = BTB1's shaders, each ported from the GLES program in the game's own
  data (sources saved in `work/btb1/shaders/`: tk2d x3 + Particles/Additive_Layer from sharedassets0 /
  36de5f3f..., Unity 4 built-ins from `unity default resources`). AssetRipper only writes dummy stubs for
  compiled shaders. `tools/shaderdump` (gen <btb>) regenerates shader_table.rs + shaders_game.h; new blend
  `softadd` (One, OneMinusSrcColor) added to engine/host. Diffuse is approximated (ambient only, no lights in BTB1).
- `tools/skelgen` (`--mod btb1 --src src\btb1 ...`) -> wip/skelgen/btb1 -> copied into core/src/btb1 (keep the
  BOOT tail of mod.rs). Fixes: firstpass DLL not referenced (its source is in the tree), base classes named
  first, override names reserved before new overloads. Decompile fixup: `virtual` removed from 32 explicit
  interface implementations (ILSpy output, invalid C#).
- Result: 503 modules, 4788 `todo_port!` bodies; `cargo check` clean; the PC build boots PlayScene with all
  scripts created (Awake/OnEnable are stubs), first shot shows EZ GUI quads with unset UVs.

## Status
- 2026-12-10: packages extracted, engines identified, signers checked, C# for BTB1-3 decompiled. Nothing ported yet.
- 2026-12-10: BTB1 exported with AssetRipper, events mapped (see Events). APKPure only has BTB2 2.8.0.
- 2026-12-10: BTB1 pipeline up on PC (pack, shaders, skeletons compile, scene boots). Next: port the 4788 bodies.
- 2026-12-10: user approved a porting workflow. Run wf_ef7e9e07-5d3 (script under
  ~\.claude\projects\C--Users-ilove-pvz-wiiu-port\dd969781-...\workflows\scripts\btb1-port-wf_ef7e9e07-5d3.js):
  16 batches p1..p16 (wip\batches.json = owned files) + engine-gaps (legacy particles, engine/www.rs + btb1/gh_server.rs
  events server, Unity 4 physics settings, TrailRenderer/Animation), each in its own copy wip\port-<id>\core, each
  followed by a review agent. Rules for porters: PORTING.md. Merge after: copy each batch's owned files (+ its
  compat_<id>.rs) and engine-gaps' engine/, unity_compat.rs, gh_server.rs, mod.rs boot tail, converter into btb\.
  Do NOT SendMessage the workflow's agents (memory: it spawns duplicate writers).
- 2026-12-10: PAUSED by the user mid-run (workflow stopped). Bodies ported per copy at the pause:
  p1 342/420, p2 261/416, p3 156/326, p4 341/419, p5 398/398, p6 296/419, p7 260/397, p8 237/364,
  p9 255/373, p10 332/415; p11-p16 not started (were queued); engine-gaps mid-work (10 files touched). No
  review ran. The work is on disk in wip\port-*; to resume, relaunch the script with resumeFromRunId
  wf_ef7e9e07-5d3: unfinished agents rerun and continue from the files in their copy (tell them to count the
  todo_port! left rather than start over). Nothing merged into btb\core yet.
- 2026-12-10: RESUMED (same run id, prompts now open with a "RESUMED RUN" note telling each job to keep the
  edits in its copy and continue from the todo_port! left).
- 2026-12-10: PAUSED again by the user. Ported 4098/5743: p1 p4 p5 p6 p7 p8 p9 p10 complete (reviews may not
  have run/finished: check the run's journal.jsonl), p2 377/416, p3 247/326, p11 13/202, p12 8/193, p13 248/377,
  p14 (GameController+HUD) 0/404, p15 (tk2d) 0/349, p16 (firstpass) 0/271; engine-gaps state unknown. Resume the
  same way (resumeFromRunId wf_ef7e9e07-5d3; finished agents come back from cache).
- 2026-12-10: RESUMED a second time (same script and run id).
- 2026-12-11: workflow DONE (34 agents, all 16 batches + engine-gaps 0 todo_port, every review "faithful";
  per-batch reports in wip\port-results.json). MERGED into btb\core (backup of the pre-merge core:
  wip\pre-merge-core): owned files + compat_p1..p16.rs + engine-gaps' engine files, unity_compat.rs,
  gh_server.rs, mod.rs. cargo check: 0 errors first try. PC boot: no crash, 600 frames, but mostly black and
  5 script exceptions: static initialisers skelgen left as `// PORT: init` (GHConst counts = 0 -> empty arrays;
  ~38 of them, owned by no batch) and 93 `// ENGINE-GAP:` helpers in compat files (stubs). Two agents fixing
  those now. Still open after that: the base-class bodies (WeaponScript/Melee/Slash/Launcher/Fruit/...) exist
  as several copies in compat_p1/p2/p3 (Rust traits cannot call an overridden default) - dedupe into one copy.
- 2026-12-11 after merge: `PORT: init` initialisers ported (38), 93 ENGINE-GAP helpers made real (new engine
  messages.rs = SendMessage/Invoke/named coroutines, json.rs = LitJson, dotnet.rs, touch_keyboard.rs, full
  keyboard/touch input; btb1/messages.rs registers by-name methods). Fixes found by booting (engine-wide):
  * Unity 4 materials store properties as repeated `data: {first: {name}, second}` -> assets.rs prop_list.
  * Unity writes primitive arrays as little-endian hex strings (tk2d `indices: 0000000003...`; all-digit ones
    arrive as numbers that kept their text) -> unity_compat::ld_vec decodes them (tk2d meshes had 0 triangles).
  * GameObject.Find("Parent/Child") paths -> engine scene::find.
  * GetComponent<Base>() must find subclasses: btb1/poly_registry.rs (generated: 486 trait/type pairs) +
    get_component_iface::<dyn BaseVirtual>() at the 24 call sites that looked up a poly base by exact type.
  * Debug: boot line `camlog` now also logs every renderer per camera (drawlog: mesh, submesh sizes, UVs, state).
  * Boss ragdoll blew apart ~10 steps after boot. Three engine causes, found with the native probe:
    - Rapier LockedAxes rotation locks + joints are unstable: rotation freezes are now a huge inertia on the frozen
      axes (sim.rs sync_mass) plus frozen spin cleared after each step (write_back). No Rapier rotation locks.
    - Unity 4 joints keep each SoftJointLimit's spring inside it (no *LimitSpring fields) and do not serialize
      autoConfigureConnectedAnchor / mass scales: builtin.rs load_cfg/joint_common defaults.
    - A soft limit of size 0 (boss: XYZ Limited, limit 0, spring 700) is a spring to the anchor: Rapier joint
      "softness" only slows error correction (no compliance), so it is now a force-based motor (k, damper).
    Boss now stands and hops for 30 s+ (head ~0.9 above body), 101 lib tests pass.
- 2026-12-10 play test (scripted touches): Joe can be dragged and flicked into the wall (a real touch rests 1-2
  frames before moving; a flick that moves on its first frame is not picked up, as in the original's
  touchBegan); the tutorial advances to "select thumbtacks"; the top-right button opens the weapon menu
  (Close Menu Button starts off-screen, as in HUD.Start). Thumbtack hits trapped "Call stack exhausted": a
  thumbtack stuck into another one was SetParent'ed under its own child -> transform cycle -> endless
  local_to_world. engine::scene::set_parent now refuses a parent that is the transform or its child, as Unity
  does (found with lldb on btb1_probe: buildtools\llvm-mingw-*\bin\lldb.exe -b -s cmds -- probe.exe ...).
  host/pc also got WASM_RT_MAX_CALL_STACK_DEPTH=20000 + 256 MB stack (wasm2c's default 500 is shallow for this
  code); the Wii U host will need a bigger depth + thread stack too.
  Weapons tab label drew as a blurry box: the label and its tab share an orthographic depth, so draw order was
  arbitrary; the transparent sort now breaks ties by straight distance (render.rs).
- Weapons as in the original (PlaySceneController.touchBegan / WeaponController.WeaponAction): a touch that
  lands on the boss grabs him (isDragging) and fires nothing; projectile weapons spawn at the touch point
  (z -0.48) and fly into the screen; quick tap/flick fires on release (within AUTO_FIRE_WAIT 0.1 s), holding
  auto-fires every COOL_DOWN_AUTO_FIRE. Checked with btb1_probe: flicks onto Joe do 7.5-8 damage, +1.3 coins
  each; wall hits give coins too (GameController.Coins, not saveFile.coins, is the live count); HP regenerates.
  Probe switches added: PROBE_STATE=N (coins/HP), PROBE_LIST="frame;substr", PROBE_SWIPE="f,dx,dy,steps",
  PROBE_TAPBOSS + PROBE_TAPOFF, PROBE_BOUNDS. Missing clips Audio/BossJoe/None, UnrealisticOuch0/1 are
  missing in the original too (Resources.Load -> null), not a port bug.
- Events checked in btb1_probe (2026-12-10/11): sale on (Friday 00:00 UTC window, isSalesOn, random locked weapons
  at 50%); crown boss: first PlayerLogin of the week -> SetHasCrown(500 coins push); daily reward: a new save
  stores today as lastDailyRewardDate (GameController.cs:929, as the original), so the first reward is the next
  day: PROBE_CLOCKJUMP (+1 day, pause/resume) -> panel with 600 coins, OK -> 14 coin pickups, tapping them adds
  the coins. Probe test helpers: env BTB_CLOCK_OFFSET_SECS (native only, btb1 compat_p12/p14 DateTime.Now and
  gh_server::now_unix), PROBE_CLOCKJUMP="f,secs", PROBE_TAPOBJ="f;object;camera|..." (camera "main" = Camera.main).
  OPEN: the port's DateTime.Now is UTC, Unity's is local time (daily reward rolls over at local midnight). Needs
  the host to pass the UTC offset (after the BTB2 engine merge, since that job owns engine/ and host/).
- Gun fixes (2026-12-11), both in engine/ (re-apply if the BTB2 engine job's copy is merged over it):
  scene.rs Transform::set_rotation normalizes like Unity (RotateLauncher zeroes q.x/q.y -> guns drew at |q|^2
  size); physics/sim.rs: an impulse on a body made this frame (Rapier mass 0, colliders not yet attached) becomes
  linvel += imp / rb.mass (bullets were spawned and fired in one frame and never moved). Probe: Handgun hits Joe.
  Probe switches added: PROBE_WEAPON="f,typeId" (PlaySceneController.SelectWeapon), PROBE_FRESH=1, PROBE_LIST
  takes "f;sub|f;sub" and prints scale/|q|/rigidbody, PROBE_FORCE also prints the Rapier mass at impulse.
  Kill + revive checked: HP 0 -> Dead, +490 coins, Recovering, stands again.
- Local time (2026-12-17): DateTime.Now is now local time in both games. Host jg_core.c computes local-minus-UTC
  (localtime/gmtime/mktime; 0 on Wii U newlib) and calls core export jg_set_utc_offset before jg_start;
  engine::time::utc_offset_ticks. now() = utc_now() + offset in btb1 compat_p12/p14 and btb2 q16/q17/q18/q24;
  TryParse with an offset/Z and ToLocalTime add it too (as .NET). Closes the OPEN item above (daily reward rolls
  over at local midnight). Car flatten: tilt mirrored to -80 (PORT, user saw the head in the original).
  Sweep 2026-12-17: no todo_port! left; ENGINE-GAPs left are editor/demo/2D-physics/SDK/iTween camera fade
  (unused) - none reachable in play.
- Physics fix (2026-12-17, sim.rs sync_bodies): a body made kinematic AND moved in the same frame got a Rapier
  kinematic target while still Dynamic (type switch comes later) -> ignored -> write_back restored the old pose.
  Broke BossScript.Flatten (garage car: parts stayed put, then flew apart at Unflatten) and likely the coffin
  lock/move (monster unhittable: all gun hits went to LeftWall). Now teleports with set_position in that case.
  DIAG logs still in: garage_car_script "car drop:", boss_script "flatten"/"attack boss:", gun_weapon_script
  "gun hit:", vertical_coffin_script "coffin:" - remove once the user confirms.
- USER RULE (2026-12-11): don't test the games myself; port everything, the user plays and I watch.
  Watching = run btbpc with `-live -out out\playN -every 30` (game's own frames every 0.5 s) + stderr log.
  Never run btb1_probe with PROBE_FRESH while the user plays: it deletes C:\save (the shared save).
- USER REQUIREMENT (2026-12-11), all four games: everything must match the originals; every shop works offline;
  every special event works offline (BTB1: daily reward / weekend sale / crown boss done in gh_server.rs; BTB2-4:
  find each game's server calls and events and answer them locally the same way).
- Play test 2 (out\play1, 2026-12-11): gun now normal size with its laser sight. Bullets still never hit: cause found,
  sim.rs body_position/rotation returned the stale Rapier pose after a script transform write (Unity 4 pushes
  it at once), so AddRelativeForce after FireBullet's localRotation reset used the spawn rotation. Fixed
  (script_moved). Joe froze 93 s after the gun pick (no idle hops): cause unknown; BossController
  update_boss_state now logs "boss diag" every 600 frames (state, hp, dragged flag, next action, timeScale) -
  read it from out\play2\stderr.txt. Remove the diag line once found.
- OPEN "too springy": frames show Joe's parts pulling far apart while he jumps / is held (joint spring 700,
  limit 0). Needs a reference of the original's motion (video of the real game) to tune against PhysX 2.8.
- PROJECT PAUSED (2026-12-11). To resume:
  1. Rerun tools\build-pc.ps1: it was stopped mid-way, so build-pc\btbpc.exe does not have the gun fixes yet.
     Then launch BTB1 for the user to try the guns.
  2. Resume the BTB2 port workflow (run wf_9cbf8451-2d1, stopped; resumeFromRunId reuses the finished agents),
     then do the merge steps listed above.
- PC cursor: host/pc main_pc.c now shows the mouse cursor by default (-nocursor hides it). Re-apply if the BTB2
  engine job's host copy is merged over host/. Real Windows clicks (PostMessage) opened the menu = mouse works.
  PC test runs share the player's save with the play window (PlayerPrefs on disk).
- Store (probe): menu 751,35 then Chalk Eraser 711,220 -> coins 800 -> 550, "Weapon Selected:ChalkEraser". Not yet
  checked: revive after a kill, costumes/offices, upgrades, daily reward / sale / crown boss on screen, sounds.
- "Too springy" (user, 2026-12-10): Joe's limbs/head hang on linear limit 0 + spring 700, damper 0, no drag.
  PhysX 2.8 solves that implicitly once per 0.02 s fixed step (heavy numerical damping); Rapier solves per
  substep (4), so it kept swinging. joints.rs build() now adds the viscous damping that equalises the decay per
  fixed step (PORT comment there): wobble after a flick down ~40-70 %. Joe hopping left/right while idle is the
  original's performMovement(JumpLeft/JumpRight), not drift.
- Mouse (PC): left button = finger on the GamePad screen, right button = touch bit 1; window is fixed 1280x720
  (not resizable) so the main_pc.c mapping mx*854/w is exact. If the window ever becomes resizable or
  fullscreen, map through the real window size / letterbox. The collection launcher must take the mouse too.
- Widescreen (2026-12-16, user picked "decorative frame"): BTB1's 3:2 room stays as is; the 16:9 side strips get
  wood panels (core/assets/btb1_frame_*.png from StoreMaterial's plank, tools/make-btb1-frame.ps1), set in
  btb1::set_widescreen_frame, drawn by engine graphics::draw_side_frame after the screen cameras; btb2 boot clears it.
- PC host prints `perf:` every 600 frames (update/draw avg+max ms, frames over 16.7 ms, gaps > 20 ms) into the
  .bat logs: read those for lag reports. BTB3 is planned later (user, 2026-12-16).
- Core prints `prof (ms/frame):` per player-loop phase every 600 frames (engine/prof.rs). First BTB1 perf line
  (old build): update ~13 ms + draw ~21 ms = ~28 fps. Generated C was -O1 (source property overrode -O2): now -O2.
- PC window is resizable; F11 / Alt+Enter = borderless fullscreen. The game draws into an off-screen 1280x720
  target (gfx_gl.c g_screen_fbo), gfx_present scales it letterboxed; mouse maps through gfx_window_rect.
- Wheel (2026-12-16, replaces the virtual finger): the host sends wheel notches + the cursor (JgExtInput.cursor,
  GamePad px, -1 = none); btb1/btb2 UIManager::poll_wheel (end of PollTouchpad) raycasts the cursor through the
  UI cameras and scrolls the UIScrollList under it by 1/3 of its viewable area per notch, eased over a few
  frames via ScrollListTo. No presses, so the wheel can no longer tap a weapon button or drag the boss.
- Weapon list drag: works (probe PROBE_DRAGAT + PROBE_SCROLLLOG: follows the finger 1:1, glides after release).
  A reward AlertPanel's full-screen FakeButton blocks all touches until its OK is tapped (as in the original).
- Render speed (2026-12-16): frustum culling in draw_camera (BTB1 menus parked at x=500 were ~1000 draws/frame),
  find_objects_of_type tests the type before the hierarchy walk, local_to_world cached during draw_camera.
  Native probe render 16 ms -> ~2 ms/frame. prof line has r:find/r:skin/r:cams/r:overlay sub-timers.
- OPEN: BTB1 Scythe hit once showed the boss parts as plain white quads (face sprites fine) for a moment.
  Probe (PROBE_TEXWATCH / PROBE_BRIGHT, user save copy) shows data correct: brightLight is its own z=-3 sprite,
  boss textures atlas0_25 never change. The Scythe's hit effect GiantBloodSplashAndDripEffect (legacy particles,
  PROBE_PARTMAT) loads right too: alpha-blended shaders 58/55, RGBA splat textures. Needs a screenshot of it.
- FIXED Scythe white squares (2026-12-16): not the blood (legacy particles were right) but the weapon's own
  Shuriken PS with the built-in Default-Particle material, whose texture the converter made plain white. btbconv
  now takes `--defaults <file>` and reads the real 64x64 soft blob from it. Pack commands now:
  BTB1 `--defaults extract\btb1\assets\bin\Data\"unity default resources"`,
  BTB2 `--defaults extract\btb2\data_merged\0000000000000000f000000000000000` (4.5 keeps it there).
  Both paks repacked + installed (old ones in the session scratchpad *.pak.old).
- FIXED boss through the floor (2026-12-16): physics sim unregister_collider dropped st.body but kept
  st.attach_parent, so a collider switched off+on (ScytheWeaponScript.OnTriggerEnter does it to every part it
  hits) came back STATIC and the boss parts had no colliders. Now attach_parent = usize::MAX on unregister.
  Probe proof: PROBE_TOGGLECOL='*BodyPart,300,40' -> stands with the fix, falls to y=-70 without.
- Boss fall diag: boss_controller update_boss_state warns "boss diag: body fell below / back on the screen"
  (y < -3.2) with velocity, kinematic, drag and state; the 600-frame diag line has the body position.
- Native probe (fast, no wasm2c/C rebuild): `cargo run --release --example btb1_probe -- <frames> head,body [from]`
  in btb\core (dot-source tools\env.ps1). Env: PROBE_FAST (fast bodies), PROBE_MASS (masses/layers at f2),
  PROBE_JOINTS (anchor errors + joint rebuilds), PROBE_FORCE, PROBE_CONTACTS, PROBE_DT, PROBE_TELEPORT,
  PROBE_MASSLOG (engine prints, native builds only). The PC host rebuild takes ~9 min now.
  PC boot now shows the office backdrop (officejoe), the HUD counters/buttons; boss lies in pieces on the floor.
- Next (old note): BTB1 first (smallest, Game Hive-signed): AssetRipper export, scene/prefab list, engine gap list vs Juice's engine.

## 2026-12-11 (later): BTB2 boots; boss, shop, wheel, Desktop copy
- BTB2 boot crash fixed: btb2 gh_const.rs had every Enum.GetNames(...).Length count left at 0 (PORT: init);
  now literal member counts (19 enums, checked against the C# sources). Also weapon_info/weapon_part_info
  display_name = LANGUAGE_COUNT empty strings, iTween update_time = 1 * 0.05.
- Engine (all games), sim.rs write_back: a non-kinematic child Rigidbody is put back at its own body pose after
  the parent's transform is written (Unity: every actor writes its own pose). BTB2 bosses have collider-less child
  bodies (headJoint/handJoints, FixedJoint to body) under `body`. cargo test 118/118.
- Bank (user choice: "Give them free"): google_iab.rs purchase_product_1 answers like the Play plugin
  (purchaseCompleteAwaitingVerification with Google's purchase JSON, unique orderId); the local gh_server answers
  android_verify_iap_prime31.php / amazon_verify_iap_rvs.php with verificationResult 1 -> the game's own
  IAPPurchaseApproved rewards it. Not yet seen by the user.
- PC host: mouse wheel = short finger drag at the cursor (menus scroll by drag in every game). Not yet seen by
  the user. A wheel over the boss in play would also drag him (same as a finger).
- TEMP diag: joints.rs diag_joint_errors logs "joint diag step N: a->b err E v v1/v2" every 15 steps when a
  joint's anchors are >8 cm apart. For the BTB2 "glitching everywhere" boss (user, 2026-12-11; still open after
  the write_back fix). Remove when fixed, with BTB1's "boss diag" line.
- BTB2 HighSchoolRightSpeakerScript NullReference on boss respawn: DelayDamage of a shock running after the old
  boss was removed; the original throws there too (Unity MissingReference). Left as is.
- Desktop copy (single file since 2026-12-17, user request): C:\Users\ilove\Desktop\Beat the Boss Collection (PC)
  holds only "Beat the Boss Collection.exe" + save\ + out\ (collection-log.txt). SDL2 is linked statically, GUI
  subsystem, icon = host/pc/btb.ico (tools/make-icon.ps1: launcher icon1..4 in a 2x2 grid). The data folder is
  appended to the exe by tools/pack-exe.ps1 (-Exe build-pc\btbpc.exe -Data btb\run\data -Out ...); jg_core.c
  serves it read-only behind real files (jg_core_pack_open). Double-click = root is the exe's folder; with a root
  argument it still runs as the dev host. Old loose files moved to btb\run\pc-old-2026-12-17. Pack source of
  truth is now btb\run\data. Refresh: tools\install-pc.ps1 (tests, build, pack, copy once the game is closed).
- Car / coffin / flatten DIAG logs removed 2026-12-17 (user: "car looks good", coffin and monster confirmed).
- Car squash (BTB2 garage): back to the C# +80 tilt. A mirrored -80 (tried 2026-12-17) sank the parts through
  the garage background (z 1.3..1.6 vs 1.5). With +80 the head sits at z 0.68 behind the car shadow (0.54),
  same draw settings as the original (all tk2d BlendVertexColor, sorting order 0).
- BOSS GLITCH ROOT CAUSE (found 2026-12-11 with examples/btb2_probe.rs, user allowed headless checks for it):
  collider-less Rigidbodies (BTB1+BTB2 headJoint / hand+foot joint bodies, 1 kg) got inertia mass*1, a
  flywheel next to the 5-10 kg parts (body Z inertia ~0.03), so Rapier could not keep their FixedJoint welds:
  limbs shook at 10-25 m/s untouched, welds stretched 0.65 m, BTB2's boss flew past +-10 units and
  BodyPart.SlowUpdate -> ResetBossFromBeingTooFar respawned him 40+ times a session. sim.rs sync_mass now
  uses 0.01*mass for a body with no colliders (PORT comment). btb2_probe: errors -> 0, boss stands and hops.
  BTB1 probe: limb speed 3.6 -> 1.1 m/s avg. Not yet seen by the user.
  Probe checks that did NOT help: Rapier rotation locks (explodes), solver substeps 1-16 / PGS 4-8,
  the write_back child-carry fix (no change; kept, it is Unity's behaviour).
- Native probes: env BTB_SAVE_DIR (native only) moves Application.persistentDataPath off C:\save - always
  set it to a scratch folder. btb2_probe: `cargo run --release --example btb2_probe -- <frames>`.
  Native-only switches: PROBE_NOCOLI=<scale> (collider-less inertia), PROBE_SUBSTEPS, PROBE_PGS,
  PROBE_ROTLOCK, PROBE_NOCARRY, PROBE_DIAGALL (joint diag every step, 1 cm threshold).- SPEAKERS SHAKING (user, 2026-12-11) ROOT CAUSE: Rapier TRANSLATION_LOCKED_Z (from FreezePositionZ, every BTB
  part uses constraints 56) plus a joint that also locks LIN_Z toward a kinematic body = degenerate row; the
  solver threw the hinged LeftSpeaker 1.8 m off its pivot for single steps (no teleport, no contact; found
  with btb2_probe PROBE_WATCH/PROBE_KICK/PROBE_EVERY + debug_body). Fix (sim.rs, PORT comments): dynamic bodies
  get no Rapier translation locks; write_back puts frozen position axes back to the pre-step value and zeroes
  that velocity. Probe: kicked speaker swings inside its +-30 deg hinge, broken one +-90, BTB2 boss 0 joint
  errors, BTB1 limb speed 0.9 m/s. Not yet seen by the user.
- btb2_probe switches: PROBE_WATCH=<name> (+PROBE_WATCH2), PROBE_EVERY=<n>, PROBE_KICK=<frame>,<vx>,
  PROBE_BREAK=<frame> (breaks the LeftSpeaker); physics::debug_body(name) prints Rapier state, joints, anchors,
  contacts. Other native-only switches: PROBE_KINNOLOCK.
## 2026-12-11 evening fixes (BTB1 + BTB2, engine-wide)
- SetActive(false) never sent OnDisable (scene.rs activation_changed returned early on the object itself,
  whose active_self was already false): hidden objects kept colliders, joints, coroutines. BTB2 classroom: the
  hidden Key caught clicks meant for the RightDesk. Fixed (activation_changed_in, root always handled).
- Packed primitive arrays ("ammoCount: 1400000014000000") that are all digits with no leading zero were packed
  by the converter as integers; ld_vec now rebuilds the hex text from the integer (btb1 + btb2 unity_compat).
  13 BTB2 guns had empty ammoCount -> IndexOutOfRange in GunWeaponManager.InitWeaponManager (guns dead).
  btb2_probe PROBE_GUNS=<frame> lists every gun's ammoCount/pumpTime (5 empty pumpTime lists are empty in the
  original prefabs too). BTB1 weapon arrays all have hex letters or a leading zero: not affected.
- MP3 AudioClips (BTB2 classroom/speaker/impact sounds) were skipped by unity_compat::ld_audio_clip: added mp3.
- Joint rest pose: a scale-only change no longer re-captures it (joints.rs sync_one scale_only). BTB2 trash can
  scales the head to 0.6 upside down; the head stayed there after being pulled out. PROBE_CAN=<frame> checks.
- Frozen position axes are held in write_back (see speaker fix); MovePosition now updates the held position.
- Probe switches added: PROBE_PICK=<frame>,x,y,... (PickGameObject + main ray), PROBE_REGCOL=<name>
  (backtrace of collider registration), physics::debug_collider(name), PROBE_KINNOLOCK.
- UnrealisticOuch0/1 "unable to load sound" warnings: the clips are not in the original APK either.
- Open: 5HitBossBox->7HitBossBoxJoint (PlayScene FixedJoint, constraints 124) logs a constant 10 m gap.
## 2026-12-11 late fixes
- Frozen position axes are Rapier translation locks again (exact against contacts). The speaker fling is now fixed in
  joints::drop_immovable_rows: a joint's linear row along an axis both bodies have frozen (or a kinematic/static
  partner) is dropped, as PhysX treats it as satisfied. Hard kicks (vx 30/-60) keep LeftSpeaker 0.369-0.373 m from
  its hinge. The write_back freeze (first speaker fix) stays behind the native switch PROBE_WBFREEZE.
- BTB2 idle boss: per-frame bob is about 2 mm with a 6-frame cycle (60 Hz Update forces into 50 Hz steps, same in
  Unity); both lock modes measure the same. User's "body shakes in place" not reproduced in the probe yet: watch live.
- BTB1 neck: ConfigurableJoint XYZ Limited, limit 0, spring 700, head 5 kg; jump gives head and body the same 3000 N
  for one step, the limbs hold the body back, so the neck stretches ~0.7 m in a jump (physics matches the C#).
- registry: OnApplicationQuit registered (BTB1 GameController + IABUIManager, BTB2 GameModel) so quitting saves.
- BTB1 real-money store items are free offline (user choice): GameController.PurchaseIAP takes the game's own
  super-mode branch (IAPPurchaseApproved); GetIAPCost shows "FREE".
- examples/audio_check.rs decodes every clip in a pack: btb1 174 clips (23 mp3, 151 wav), btb2 264 (225 mp3,
  39 wav), 0 bad. Only missing sounds at runtime: BTB1 UnrealisticOuch0/1 and "None" (absent in the APK too).
- Probe switches: btb2_probe PROBE_JITTER=<from>, PROBE_TRACE=<from>,<to>, PROBE_MOVE=<frame>,dx,dy.
- Reference videos from the user: Downloads\Beat the Boss 2 - Gameplay.mp4, Downloads\btb1.mp4.- BTB2 bank purchase faded the screen and gave nothing: compat_q24 hashtable_keys/hashtable_get were empty stubs, so
  IAPHandler.VerifyIAPReceipt threw on "orderId". Now they read compat_q23's real tables; PROBE_BUY=<f>,<bank id>
  (3 = Coins1) shows 2000 -> 7000 coins. compat_q13 ht_* stubs left: only BundleHandler stage bundles (unused in 2.8.0).
- Joints capture their rest pose from the poses at OnEnable (Unity creates the PhysX joint then), not at the first
  physics step. BTB2's menu push box (5HitBossBox, FixedJoint to the menu's 7HitBossBoxJoint) was captured after
  HUD.Start moved the menu, so it stopped 1.9 m short; now it rides 0.85 m beside the menu and shoves a boss standing
  near the right (PROBE_MENU=<f>, PROBE_MOVE).
- PC host: interactive runs capped at 60 fps after SwapWindow (vsync ran 120/144 Hz screens faster).
- BTB1 bosses: all 10 costume prefabs spawn without errors; drawn from the probe's per-corner UVs
  (scratchpad draw-bosses.ps1) every boss looks right at rest. PROBE_BOSSES="start,period" in btb1_probe.
- btb1_probe PROBE_ALLWEAPONS="start,period,from,to": selects each weapon, holds+drags then taps on the body,
  prints "WPN id name hp a -> b".
### 2026-12-11 night
- BTB1 loose body: Joe's limb/neck ConfigurableJoints are XYZ Limited, linear limit 0, spring 700 (PhysX 2.8 soft
  limit). Modelled as a force spring, the head floated ~0.1 m above the collar (stand-up force 126 N avg, gravity 13)
  and stretched far on jumps. The reference video (Downloads\btb1.mp4) shows the head on the shoulders standing and
  jumping, so PhysX 2.8's soft limit acts as a hard velocity constraint. joints.rs build(): a zero-size soft linear
  limit is now a plain lock (Rapier softness is compliant, ~2 Hz, worse). PROBE_SPRINGLIMIT restores the old model.
  BTB2 has no such joints. Revisit for BTB3 (PhysX 3 soft limits are real springs). Arms hang at their 40 deg
  angular Z limit, as in the video.
- BTB1 skins: PROBE_SKINS="start,period,c1,c2.." spawns costumes and prints every rigidbody vs body (+rot z).
  Joe/Rosenberg/Heather switch cleanly (5 joints, parts in place).
- BTB1 store: HUD.StoreButtonSelected coin/diamond packs call IABAndroid.purchaseProduct directly (not
  GameController.PurchaseIAP). The stub now always answers purchaseSucceeded (-> IAPPurchaseApproved). Probe
  PROBE_STORE="frame,item;..": Coin1 +2500, Coin4 +200000, Diamond4 +6180, DoubleIncome -350 dia, BossJin and
  OfficeDavid -10000 coins each, Revive -100 coins. Items need enough coins/diamonds first (NeedMoreCash otherwise).
- BTB2 "gun freezes the boss": PlayScene.TouchBegan drags any DraggableObject body part under the touch whatever the
  weapon (spring 3000*mass, maxDistance 0) and fires the weapon too, so holding the button on him holds him. Same in
  the original. PROBE_FIRE="sel,weaponId,first,taps,period" (+PROBE_FIREHOLD frames, PROBE_FIRESTILL).
- Render interpolation (physics::interpolate_for_render, engine::render): dynamic bodies are drawn between their
  pre- and post-step poses (60 fps draw vs 50 Hz physics), then put back; scripts/physics never see it. Fixes the
  small constant BTB2 body shake (a 6-frame stall/pop). PROBE_NOINTERP turns it off.
- BTB2 bank confirmed by the user's session (Diamonds4, Coins6, weapons bought).
## 2026-12-15/16 fixes (user-verified in play)
- Gun freeze (BTB2, likely BTB1 too): engine/scene.rs set_parent divided local scale by
  `parent_scale.max(1e-12)`, which turned a flipped (negative-scale) parent into 1e-12. GunWeaponManager
  parents each bullet shell to the gun for one AddRelativeForce, so shells became 1e12 units wide and the
  solver went NaN every step; Rapier's NaN quarantine then froze the boss island. Fixed with a sign-keeping
  divide. User: "it looks right now". Log check: zero "went non-finite" lines.
- physics/sim.rs guards (Unity behaviour): non-finite AddForce/AddTorque/velocity/transform pose/
  MovePosition are rejected with a warning; quarantined bodies are re-enabled and logged.
  TEMPDBG still in: NANDBG block after step_with_events (first 3 quarantines), joints "fast diag",
  play_scene_controller TOUCHDBG. Remove on the next cleanup pass.
- Particles (engine/particles.rs): max-particle-size clamp used the perspective formula for orthographic
  cameras (every BTB2 stage camera). ViewCtx.ortho_size added; view height = 2 * orthographicSize; stretched
  billboards face -cam_fwd under ortho. Fixed the fire alarm rain and the Pepper Spray ("Tear gas") cloud,
  both confirmed by the user.
- Fire alarm water: collision plane refs another prefab (Ground.prefab); assets.rs external GO resolver.
  The main drops' renderer and Trail size are 0 in the original (only Pool streaks + splashes show).
- Boss shakes slightly (4 mm / 1 deg at 10 Hz): BossScript.PlayStandUpAction adds force every Update at 60 fps
  vs 50 Hz physics, so one step in five gets two pushes. Same in Unity; left as is unless the user's phone
  shows it smoother.
- btb1_probe PROBE_ALLWEAPONS reports hp unchanged because its taps often drag the boss; the user's BTB1 log
  shows real damage (hp 114.5). Don't trust that sweep for damage.
- Desktop .bat files always log to out\btbN-log.txt.- Birth sub-emitters (engine/particles.rs remove()): sub_state was cleared whenever a particle died in a step
  that also emitted, resetting every rate accumulator; fire alarm rain had 17-55 streaks instead of ~110.
  Now resized to the particle count before swap_remove. Affects every birth sub-emitter (BTB2 blood too).
  Stretched billboards lay texture U along motion (Unity does too), so rainStreaks.png drops render sideways
  in the original as well - not a port bug.- Boss floor tunnelling: rigidbodies tagged "BodyPart" (BTB1 + BTB2 boss parts) always get Rapier CCD
  (sim.rs, PORT note). Probe with AK47 fire: no NaN, no resets. Joint/fast diag and NANDBG now only with
  PROBE_JOINTDIAG / PROBE_DIAGALL / PROBE_NANDBG.
## 2026-12-17 BTB2 fixes (football, trees, boss friction, info panel, game switch)
- Mesh channels (converter/src/mesh.rs): Unity 4 meshes have 6 channels (vertex, normal, color, uv0, uv1,
  tangent), Unity 5-2017.3 have 8; the engine reads 2017.4+ numbering (3 color, 4 uv0). The converter now
  remaps, so imported 3D meshes keep their UVs (BTB2 footballs / sport balls were plain white). btb1.pak and
  btb2.pak rebuilt with --unity4 --defaults (see the pack commands above). btb3.pak not rebuilt (2017.4 has
  the new layout already, but check its channel count if a BTB3 model draws untextured).
- Fully rotation-frozen dynamic bodies (constraints FREEZE_ROTATION, e.g. ChristmasTreePrefab constraints 126,
  mass 500): sim.rs write_back puts the rotation back after each step. Two trees touching tipped each other
  over through the huge-inertia stand-in.
- Static friction (sim.rs Hooks::modify_solver_contacts): colliders whose static friction > dynamic get
  MODIFY_SOLVER_CONTACTS; the manifold uses the combined static friction while the tangential slip is under
  0.1 m/s. user_data bits 64..96 = static friction, 96..98 = friction combine. BossMaterial is 0.3 / 0: dead
  bodies no longer slide, and a knocked-over boss stands up again (btb2_probe PROBE_KICK=200,14: upright by f550).
- Launcher info panel: BTB2's weapon list wood (hudMenuBG pieces, make-launcher-art.ps1 New-Btb2Panel -Wood).
- PC host gfx_reset clears the screen target, so a game switch starts black (BTB2's splash had faded in over the
  launcher's last frame, info panel included).
- btb2_probe: PROBE_TREE / PROBE_BALL spawn the weapon via its manager's CreateWeapon (past any menu),
  PROBE_MAT="<frame>[+every];name" prints transforms, tk2d verts, materials and mesh UVs, PROBE_HIDE.
- Size (2026-12-17): trailers re-encoded from the q6 MJPEGs to -q:v 11 (148 -> 89 MB, frame counts checked;
  q6 originals kept in wip\trailers-q6). install-pc.ps1 packs with -Exclude btb3.pak, pack_report.txt (put
  btb3.pak back once BTB3 is startable). Exe 444 -> 333 MB. Info panel slideshow = screenshots + GAME_PICS ads.
- 2026-12-17 (evening) launcher + rename:
  - Program renamed "Charliebear31 Android Collection": window title (main_pc.c), exe name and Desktop folder
    "Charliebear31 Android Collection (PC)" (install-pc.ps1 renames the old folder/exe once; saves stay), credits_1.
  - Credits: credits_5 "Beta tested by DarkTemple32". Credits left the Settings list (ROW_NAMES 8 rows); it opens from
    the heart button (launcher.rs HEART, bottom middle; art\btb2_heart.png = hudHeartButton with the heart moved 7 px
    down) with BTB2's soundRevive1 (launcher\revive.mp3).
  - Bosses behind the menus (launcher.rs BOSSES/Jumper/BossMode): BTB2 store pictures (art\bosses\btb2_*.png from
    BossIconHUDCollection, atlas0_13), 3 at a time (BOSSES_ON), small (BOSS_SCALE 0.55), moving like
    BossScript.PlayNextRandomAction (hop left/right 30% each, dance ~9%, else stand) about twice as often; each stays
    12-22 s, hops off the nearest side and a random other one hops in. User rejected weapon ICONS falling on them
    (art\weapons\*.png = WeaponIconCollection cut-outs, unused): wants the REAL weapons acting -> needs a live BTB2
    scene behind the launcher; not started, asked the user.
  - Info panel slideshow = screenshots + GAME_PICS ads (fitted). Fact-card load warnings silenced.
  - tk2dTextMesh.OnDestroy: no NullReference when the engine already removed the MeshFilter (stage reload error).
  - Spinning turret reported "doesnt work": probe (PROBE_TURRET=200 [+PROBE_TURRET_TOUCH=1 real held press,
    PROBE_TURRET_HOLD=1 forced drag flag]) shows a held press on the turret picks it, spins it to 5.48 (>= minSpeedToShoot
    4) and fires. Open: the frozen-position turret root (constraints 126) drifts up ~0.02 u/s in the probe.
  - Arcade basketball: original has no drag (ArcadeBallStageObjectScript canSwipe only: press+release within 0.3 s
    flicks it). Not probed in the Arcade stage yet.
  - Weapon code scan: 0 todo_port!/unimplemented! bodies in btb1 (123 weapon files) and btb2 (295).
  - The rename to "Charliebear31 Android Collection" was TAKEN BACK by the user the same evening (reverted in main_pc.c, install-pc.ps1, credits_1): the program, exe and Desktop folder stay "Beat the Boss Collection".
  - Later the same evening: heart moved beside the gear (HEART 1126,660) and its art rebuilt at 2x (148 px): empty hudHeartButton disc + the game's own heartIcon sprite centred (replaces the patched 74 px one). Real weapons in the launcher: user dropped it ("nvm about the weapons").
  - Launcher bosses REMOVED (user, 2026-12-17 late): all Jumper/BOSSES code deleted from launcher.rs; boss_*.png left in run\data\launcher but excluded from the pack; art\bosses kept.
- BTB3 reuse pass 2 (2026-12-17 late, user: "also port btb3 dont use a ton of usage"): reuse-btb3.ps1 now keeps crate::btbN::compat_* paths pointing at the source game (helpers are shared, not copied). 62 files copied, 28 reverted by revert-broken.ps1 (they pass btb2 game types into compat helpers) -> 34 more files done (71 of 151 identical). Todo bodies left: 8346. Still skeleton (need btb3 copies of the helpers): bullet_hole_weapon_script, tube_man_weapon_script, animate_position, animate_rotation, animate_rotation_euler, animate_scale, auto_sprite, crash, ez_drag_drop_helper, fade_audio, nuke_aim_script, punch_position, punch_rotation, punch_scale, simple_sprite, simple_sprite_mirror, sprite_base, sprite_text_mirror, tk2d_demo_anim_controller, tk2d_demo_runtime_sprite_controller, tk2d_text_geom_gen, tune_audio, ui_action_btn, ui_btn_change_panel, ui_btn_www, ui_panel_tab, ui_text_field_mirror, color_channel. Next: the changed/new files along the boot path (LoadingScene scripts first).
- BTB3 batch (2026-12-17 late): LoadingScene uses only LoadingModel, tk2dSprite (x3), SpriteText. LoadingModel fully ported (15 bodies; GDPR panel shows on first run until SetPrivacyAccepted - its panel script is not ported yet; uses btb2::compat_q13 instantiate/destroy). Next: tk2dSprite + tk2dBaseSprite + tk2dSpriteCollectionData/Definition (25 / 58 / 21 / 4 changed lines vs BTB2: adapt the BTB2 ports), then SpriteText + SpriteRoot (277 / 42 changed lines vs BTB2), then the GDPR panel script and PlayScene's GameModel.
- BTB3 batch 3 (2026-12-17 late): tk2d_sprite, tk2d_base_sprite, tk2d_sprite_collection_data, tk2d_sprite_definition =
  BTB2's ports copied (crate::btb2:: -> crate::btb3::, compat_* left at btb2) + BTB3's differences by hand: definition
  fields normalizedUvs / materialIndexData, collection DestroyMaterialInsts + ClearDictionary (UnloadTextures calls the
  first), SetPositions normals/tangents length tests, box collider size Mathf.Abs. The C# comment blocks in those four
  files are still BTB2's text. btb3::unity_compat now re-exports btb2's Color32 and BoxCollider2D (shared types let
  reused files call btb2 helpers): do the same for other small types when a copy fails on "expected btb2::..".
  Todo bodies left: 8249. Next: SpriteText + SpriteRoot (+ their EZ GUI bases), then the GDPR panel, then GameModel.
- User 2026-12-17: "sometime weapon textures go sideways which they shouldnt in btb2" - not found by reading
  (tk2dSprite UV/geometry paths match the C#); need which weapon / when. User also asked to match all weapon code to
  the APK for btb1-3: marked deviations are few (btb1 6 PORT notes in weapon files, btb2 34); a real line-by-line
  audit of the ~410 weapon files needs a multi-agent run (asked the user, usage).
- Weapon audit (2026-12-17, stopped by user at 5/22 batches, ~100 of 427 files; batch lists in wip\weapon-audit): fixed col_rb helpers (btb1 compat_p2, btb2 compat_q3/q4) + btb2 grenade base = Unity 4 collider.rigidbody (own object only, was attachedRigidbody: compound bodies pushed once per child); btb2 pe_set_emit / pe_set_local_velocity were no-ops (zit flow, weapon part items); btb1 truck Update calls SpawnedCarWeaponScript.car_update. Unchecked batches: rerun reviews for batch_05..21 if the user asks.

## BTB3 batch 4 (2026-12-18)
- SpriteBase (C# identical) and SpriteRoot copied from the BTB2 ports. SpriteRoot's ClippingRect.set gained BTB3's
  "all clip pcts == 1 -> clipped = false". Skeleton backups in the session scratchpad (*.btb3skel.rs).
- The BTB2 ports call compat_q7/compat_q8, which are typed to BTB2 classes, so btb3/compat_q7.rs and btb3/compat_q8.rs
  are BTB3 copies (paths retyped). The AutoSpriteControlBase and UIButton sections are left out of the btb3 copy of
  q8; port them from BTB3's own C# together with those classes (BTB3's versions differ).
- Next: SpriteText. BTB3's is a newer EZ GUI (UITextBase/IUIText overrides, characterSpacing, maxWidthInPixels,
  password/masking, CreateInstance(IControl)); port it from BTB3's C#, using the BTB2 port only for the shared parts.

## BTB3 batch 5 (2026-12-18)
- SpriteText fully ported (105 bodies): 63 identical C# bodies transplanted from the BTB2 port, 24 changed ones
  re-ported to BTB3's C# (new characterSpacing in SpriteFont.GetWidth overloads, Layout_Line's xOffset shift,
  PixelSize divides, OnChange moved to UITextBase, Start without the unsupported-chars log), 18 new (property
  setters, CreateInstance, Copy(IUIText)). DoMirror is editor-only (PORT note). SpriteFont and UITextBase done.
- Tool: scratchpad st-transplant.ps1 matches each todo to the BTB2 function with the same name and identical C#
  comment block and copies its body (-NoConvert for plain classes; default rewrites self -> this/st(this) for
  SpriteText-style generic bodies). Skeleton backups: scratchpad *.btb3skel.rs.
- UIManager: 41 identical bodies transplanted + BTB2's port helpers (pi, find_insertion_point_opt, poll_wheel).
  btb3/compat_q9.rs is a BTB3 copy of btb2 compat_q9's c7 module without its button submodules.
  EZScreenPlacement: 16 identical bodies transplanted.
- Next: UIManager's 11 changed functions (Awake, DispatchInput, DispatchHelper, PollMouse, PollKeyboard,
  ProcessKeyboard, Detarget, DetargetAllExcept, Retarget, GetPointer, SetFocusObject) and EZScreenPlacement's 4
  (Start, ScreenPosToWorldPos, SetCamera, WorldToScreenPos). Then the GDPR panel, GameModel.
- btb3 todo bodies left: 7548

## BTB3 batch 6 (2026-12-18)
- UIManager: all 52 done. BTB3 changes: Awake sets Screen.autorotate* (PORT: no effect on PC), DispatchHelper
  sends OnInput also on MOVE_OFF, ProcessKeyboard backspace only when insert > 0, SetFocusObject opens the
  keyboard with an empty placeholder for password fields. gameObject.active (obsolete) = activeInHierarchy.
- EZScreenPlacement: all done. BTB3 renamed screenSize -> viewportPixels and ScreenPosToWorldPos measures from
  renderCamera.pixelRect (adds SCREEN_LEFT / SCREEN_BOTTOM cases). RelativeTo ctors + methods copied.
- btb3/unity_compat.rs TouchScreenKeyboard now re-exports engine/touch_keyboard (as BTB2 does).
- Next: the GDPR panel script, then GameModel.
- btb3 todo bodies left: 7529

## BTB3 batch 7 (2026-12-18)
- GDPRPanelScript done (all 15 languages; English is what engine::application::system_language() returns).
  btb3 uc::Text (legacy UnityEngine.UI.Text) now holds its string (set_text) but is NOT drawn yet: engine/ui
  only draws TMP text. Needed before the GDPR popup / other UI.Text labels show.
- GameModel done (84 bodies). BTB3's GameModel is a different class from BTB2's: it forwards to WeaponModel,
  PlayerModel, StageModel, SaveModel etc. (those are still todo). Short-hands wm()/pm()/sm() are PORT helpers.
- btb3 uc::DateTime / TimeSpan got real methods + operators (utc_now, now, from_*, total_*, +/-).
- btb3/compat_q23.rs: BTB3 copy of btb2 compat_q23 (object boxing, StringReader, find_go, instantiate_at,
  + resources_load_go). MiniJSON (Assembly-CSharp\MiniJSON) = BTB2's firstpass MiniJSON port retyped (same C#).
  The firstpass MiniJSONV copy is a different version, still skeleton.
- Scratchpad fill-bodies.ps1 + gm-map.txt: fills simple bodies from a name => body map.
- Next: the models GameModel forwards to (SaveModel, PlayerModel/PlayerInfo, WeaponModel, StageModel).
- btb3 todo bodies left: 7418

## BTB3 batch 8 (2026-12-18) - GHTool, saves, player, stages

- GHTool: 47 BTB2 bodies transplanted + 40 BTB3-only ones (dict/list readers, time-span text, MoveIn/MoveOut,
  GetBakedPosition, ChangeSprite, GetSkinFrom, CreateHUDPrefab, TryConvert...). 5 left: generic enum helpers
  (GetListOfEnums, GetEnumString x2, GetEnum<T>) that nothing in BTB3 calls.
  BTB3 overload numbers differ from BTB2 (extra MoveTo/Move overloads): move_to_3 / move__3 are the 7-arg ones.
- btb3/compat_q17.rs (new): type-free helpers from btb2 compat_q17 (split, substring, enum_parse, get_comp...)
  + .NET text: int/bool TryParse, concat_obj (string.Concat(obj, "")), DateTime and TimeSpan ToString/Parse,
  resources_load_text / resources_load_texture, try_convert_obj. obj_to_string now prints DateTime/TimeSpan
  like .NET so MiniJSON saves round-trip.
- GHEncryption (UTF-16 char add/sub with the 9-number key) done.
- Saves: SaveModel + SaveFile done. SaveFile is ISerializable with 3 values (saveCount, lastSavedVersion,
  masterSaveString = encrypted JSON of every model's save string). PORT: BinaryFormatter is replaced by
  uc::SerializationInfo::to_bytes/from_bytes (our own little-endian name/value stream). Files
  BEAT_THE_BOSS_3_SAVE_{0,1,2}.adat in Application.persistentDataPath, newest saveCount wins, as on the phone.
  Phone saves cannot be loaded (different stream format); nobody asked for that.
- PlayerModel + PlayerInfo done. Note: the shipped APK's PlayerInfo.GetCoins/GetDiamonds return 999999900
  (fixed balance), kept as is. DecrementRevives does revives++ in the C# too.
- StageModel + StageInfo done (StageInfo.txt table, construction timers, speed-up).
- Scratchpad fill-blocks.ps1: map file of "@@ name" blocks -> fills `todo_port!` bodies (and the
  `let this = ...; todo_port!(void ..); this` constructors). Maps: ghtool/savemodel/savefile/playermodel/
  playerinfo/stagemodel/stageinfo-map.txt.
- Next: WeaponModel (40), WeaponInfo (13), WeaponPartInfo (6); then the HUD/menus GameModel drives.
- btb3 todo bodies left: 7213 (counting `todo_port!("`; plus 220 `todo_port!(void` constructors)

## BTB3 batch 9 (2026-12-18) - no mods, weapons, dropped initializers

- USER RULE: no mods in the port. The BTB3 APK is a patched build. Restored the game's own code, marked
  `// PORT: un-modded`: PlayerInfo.GetCoins/GetDiamonds (APK: return 999999900f) -> coins/diamonds +
  GOODS_OFFSET; GameModel.HasEnoughCoins + PlayerModel.HasEnoughCoins (APK: return true) -> GetCoins() >= cost;
  PlayerInfo.DecrementRevives (APK: revives++) -> revives--. A scan of one-line constant returns found no other
  money/unlock patches (WeaponInfo.GetAssembleTimeLeftInFloat `return 0.5f` left as is: no caller depends on
  it for gameplay). IAP buying is still free on PC (standing rule), the in-game coin/diamond prices are real.
- WeaponModel (40), WeaponInfo (13), WeaponPartInfo (6) done.
- skelgen bug found + fixed by hand: field initializers with a non-literal size / value came out as
  Default::default(): GHConst *_COUNT (Enum.GetNames(..).Length) were 0, StatsModel counts too, and arrays like
  `new T[GHConst.X_COUNT]` (WeaponModel, BossModel, MainMenuScript, PlayScene.allDropItems,
  WeaponManagerHandler) were empty. All set now (counts from the enums' variant counts). If a new
  index-out-of-range shows up on an empty Vec, check the C# field initializer first.
- btb3 todo bodies left: 7156

## BTB3 batch 10 (2026-12-18) - bulk reuse of BTB1/BTB2 bodies

- Every BTB3 function whose C# comment is byte-identical to a ported BTB2 (else BTB1) function of the same
  file name got that body (scratchpad st-transplant.ps1 -NoConvert, 303 class/file pairs, 3053 SAME).
- Carried imports + helpers: per-file `use` lines from the source file (only when the btb3 module exists),
  file-level helper fns, and the BTB2/BTB1 compat helpers the bodies call, copied into
  `src/btb3/compat_b2.rs` (paths switched to btb3) with a `compat_b2::prelude` standing in for the
  btb2 `compat_q1/q2/q14` / btb1 `compat_p1` preludes (`cq` there = compat_b2).
- Anything that did not type-check against BTB3's classes (BossScript has no Virtual trait in BTB3, BTB2-only
  weapons/BossID, different param names, ...) was put back to its skeleton `todo_port!` (from the pre-sweep
  backup) and its helper deleted from compat_b2. So every reused body compiles unchanged; DIFF functions
  (886, C# differs) were not touched.
- Result: 0 errors; todo bodies 7156 -> 5067 (+218 void ctors).
- Scripts (scratchpad, not durable): st-transplant, carry-imports, b2-extract, fix-round, revert-fns,
  prune-b2/prune-all, round.ps1; pre-sweep backup btb3-backup-pre-sweep.
