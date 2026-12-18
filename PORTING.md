# Porting Beat the Boss 1's C# to Rust (btb/core/src/btb1)

Read btb/NOTES.md first. The method is Juice Galaxy's (juice/PORTING.md: read its "Type mapping", "Method
rule" and "Faithfulness" sections, they apply unchanged). This file adds what is different for BTB1.

## Source
- C#: `btb/src/btb1/Assembly-CSharp*/` (ILSpy output of BTB1 2.64, Unity 4.0.1f2, Mono). Every generated
  function in `core/src/btb1/**.rs` has its C# pasted above it as `//` comments; port that block.
- Skeletons: `tools/skelgen` (Roslyn). Structs, fields, serialized-field loaders, registry, overload names
  (`_1`, `_2` in declaration order), virtual traits (`SpriteRootVirtual`, `WeaponScriptVirtual`, ...) are
  generated and compile. Do not regenerate.
- Scene/prefab data: `btb/work/btb1/export/ExportedProject/Assets` (AssetRipper, Unity YAML). Resources:
  prefabs, audio, `officespritecollections` (tk2d), `documents` (BossText, Hints, Localization, StoreInfo,
  WeaponInfo, WoundInfo, objectives, misc text tables).

## Rules
1. Line by line, same order, same names in snake_case, same magic numbers, same random-call order
   (`UnityEngine.Random` = `crate::engine::random`, one global state). No stand-ins, no "simplified"
   versions: the user rejected approximations in earlier ports. Anything that truly cannot be exact gets
   `// PORT: <reason>`.
2. Edit only the files your job lists (in your own work copy). If you need a signature or field in a file you
   do not own, do not edit it: call what exists, and list the change in your report. If you need a helper
   that does not exist anywhere, put it in your own new file `core/src/btb1/compat_<job>.rs` (add
   `pub mod compat_<job>;` to your copy's btb1/mod.rs) and list it in your report.
3. Do not edit `core/src/engine/**` or `btb1/unity_compat.rs` (the engine-gaps job owns them). If the engine
   lacks a Unity API you need, write the call as it should be (Unity name in snake_case on the engine type
   that owns it) inside a helper in your compat file with a `// ENGINE-GAP:` comment and the closest correct
   behaviour you can build from existing engine calls, and list it in your report.
4. Unity 4 APIs: `gameObject.active` / `SetActiveRecursively` = Unity 4 semantics (active sets the object
   only, SetActiveRecursively sets the whole tree); `renderer.material`, `animation.Play` (legacy Animation
   in engine/animation.rs), `particleEmitter.emit` (`uc::ParticleEmitter.emit`, engine-gaps makes it real),
   `Application.LoadLevel` (engine scene load), `iPhoneSettings`/`Handheld`/`Screen` (engine where it exists).
5. Web requests: `engine::www::{WWW, WWWForm}` (fixed API, see engine/www.rs):
   `WWW www = new WWW(url, form); yield return www;` -> `let www = WWW::new_post(&url, &form); WWW::wait(&www).await;`
   then `www.error()` / `www.text()`. The servers answer locally (engine-gaps writes btb1/gh_server.rs), so
   keep every URL and form field exactly as in the C#.
6. Ad, analytics, offer-wall and store SDKs (PlayHaven, SponsorPay, Tapjoy, Flurry, ChartBoost, Aarki, Kiip,
   Google IAB, JNI, CallJavaCode, Prime31): port the C# classes as written, but every call into Java/
   Objective-C (`AndroidJNI*`, `AndroidJavaClass/Object`, `[DllImport]` externs) behaves like a device where
   that SDK/service is not installed: no-op, return null/false/0/"", and fire the SDK's own "failed / not
   available" callback where the C# has one, so the game takes its offline path. Mark each with
   `// PORT: no <SDK> on PC/Wii U`. In-app purchases: billing reports "not supported" (the game's own
   handling of that case). OnGUI demo screens (SponsorPaySDKDemo, *UIManager test GUIs): leave the body as a
   `// PORT: SDK demo GUI, not in the shipped scene` no-op only if the class is in no scene/prefab
   (grep the export for its script guid/name first).
7. Coroutines: `IEnumerator` + `yield` -> the generated `async fn`; `yield return null` =
   `coroutine::next_frame().await`, `new WaitForSeconds(t)` = `coroutine::wait_seconds(t).await`,
   `StartCoroutine(X())` = `coroutine::start_coroutine(&s.base, Type::x(self.clone()))`.
8. Unity's `obj == null` on a destroyed object is true: use the engine's destroyed check where the C# compares
   Unity objects with null.
9. Strings: C# `string.Format`, `ToString()`, `int.Parse` etc. through `engine::clr` (exact .NET formatting).

## Checking your work
- In your work copy: `. C:\Users\ilove\pvz-wiiu-port\btb\tools\env.ps1; $env:CARGO_TARGET_DIR = "<copy>\target";
  cd <copy>\core; cargo check --target wasm32-wasip1`. It must pass with your files ported.
- Your files must have no `todo_port!` left, except bodies you could not port for a reason you list.
- Do not run the game, Cemu or any window (the user wants all porting first, testing once at the end).
