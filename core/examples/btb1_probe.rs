//! Native BTB1 probe (no window, no wasm2c): boots the game like btbpc.exe and prints the world positions
//! of the named objects every frame. Much faster to rebuild than the PC host for logic/physics debugging.
//!   cargo run --release --example btb1_probe -- <frames> <name,name,...> [from_frame]
//! Env: BTB1_PAK (default ../run/data/btb1.pak), JG_BOOT (default "btb1").

thread_local! { static DRAG0: std::cell::Cell<(f32, f32)> = std::cell::Cell::new((0.0, 0.0)); }
thread_local! { static SWIPE0: std::cell::Cell<(f32, f32)> = std::cell::Cell::new((0.0, 0.0)); }

fn main() {
    // PROBE_FRESH=1: start from a new player (native runs keep the game's saves in C:\save, the engine's "/save").
    if std::env::var("PROBE_FRESH").is_ok() {
        for n in ["KICK_THE_BOSS_SAVE_0.bin", "KICK_THE_BOSS_SAVE_1.bin", "KICK_THE_BOSS_SAVE_2.bin", "playerprefs.txt"] {
            let _ = std::fs::remove_file(format!("/save/{n}"));
        }
    }
    let a: Vec<String> = std::env::args().collect();
    let frames: u32 = a.get(1).and_then(|s| s.parse().ok()).unwrap_or(120);
    let names: Vec<String> = a.get(2).map(|s| s.split(',').map(|x| x.to_string()).collect()).unwrap_or_else(|| vec!["body".into(), "head".into()]);
    let from: u32 = a.get(3).and_then(|s| s.parse().ok()).unwrap_or(0);
    if std::env::var("BTB1_PAK").is_err() {
        std::env::set_var("BTB1_PAK", concat!(env!("CARGO_MANIFEST_DIR"), "/../run/data/btb1.pak"));
    }
    if std::env::var("JG_BOOT").is_err() { std::env::set_var("JG_BOOT", "btb1"); }
    btb_core::jg_start(1280, 720);
    let mut dumped = false;
    for f in 0..frames {
        if !dumped && std::env::var("PROBE_MASS").is_ok() && f == 2 {
            dumped = true;
            for g in btb_core::engine::scene::world().objects.iter() {
                if let Some(r) = g.get_component::<btb_core::engine::physics::Rigidbody>() {
                    if g.name.contains("head") || g.name.contains("Joint") || g.name == "body" || g.name.contains("Wall") || g.name.contains("Hand") || g.name.contains("Foot") {
                        println!("mass {} m {} I {:?} kin {} layer {} pos {:?} cons {}", g.name, r.mass, r.inertia_tensor_get(), r.is_kinematic, g.layer, g.transform.position(), r.constraints);
                    }
                }
            }
        }
        // PROBE_DRAG="start,len,dx,dy[;start,len,dx,dy...]": at frame `start` touch the boss's body where the
        // main camera shows it, move the touch by (dx, dy) GamePad pixels (854x480, y down) over `len` frames,
        // then lift. PROBE_TAP="frame,x,y[;...]": a one-frame touch at GamePad pixels.
        // PROBE_ALLWEAPONS="start,period,from,to": selects weapons from..=to one after another (period frames each);
        // in each window: a hold on the boss's body that drifts 60 px (guns, held weapons, aimed throws), a release,
        // then three taps on the body. Prints "WPN <id> <name> hp a -> b" at the end of each window.
        // PROBE_BOSSES="start,period": spawns every costume (PlaySceneController.SpawnBoss, forced, reset position)
        // one after another; 30 frames after each spawn lists every renderer under the boss (active, material,
        // textures, mesh vertices and uv range, world position) and the parts' positions.
        // PROBE_SKINS="start,period,c1,c2,...": spawns the given costumes one after another (as the costume menu
        // does: PlaySceneController.SpawnBoss, forced, reset position); at +2, +30, +90 and +period-1 frames prints every
        // rigidbody under the boss relative to `body` (position offset, kinematic, scale) and the joint count.
        // PROBE_STORE="frame,item;frame,item...": HUD.StoreButtonSelected(item) (the store's buttons); coins/diamonds
        // and the item's purchase count printed before and 90 frames after.
        if let Ok(spec) = std::env::var("PROBE_STORE") {
            use btb_core::btb1::assembly_c_sharp::{store_item::StoreItem, game_controller::GameController, hud::HUD};
            for d in spec.split(';') {
                let v: Vec<i32> = d.split(',').filter_map(|s| s.trim().parse().ok()).collect();
                if v.len() != 2 { continue; }
                let it = StoreItem::from_i32(v[1]);
                let state = || GameController::instance().map(|g| (g.coins(), g.diamonds(), g.get_store_item_purchase_count(it)));
                if f as i32 == v[0] {
                    println!("STORE f{f} {:?} before (coins, diamonds, count) {:?}", it, state());
                    match btb_core::engine::scene::world().objects.iter().find_map(|o| o.get_component::<HUD>()) { Some(h) => h.store_button_selected(it), None => println!("no HUD") }
                }
                if f as i32 == v[0] + 90 { println!("STORE f{f} {:?} after {:?}", it, state()); }
            }
        }
        if let Ok(spec) = std::env::var("PROBE_SKINS") {
            use btb_core::btb1::assembly_c_sharp::{costume_type::CostumeType, play_scene_controller::PlaySceneController, game_controller::GameController};
            let v: Vec<u32> = spec.split(',').filter_map(|s| s.trim().parse().ok()).collect();
            if v.len() >= 3 && f >= v[0] {
                let (k, t) = (((f - v[0]) / v[1]) as usize, (f - v[0]) % v[1]);
                if k + 2 < v.len() {
                    let ct = CostumeType::from_i32(v[k + 2] as i32);
                    if t == 0 {
                        let psc = btb_core::engine::scene::world().objects.iter().find_map(|o| o.get_component::<PlaySceneController>());
                        if let Some(p) = psc { let g = p.spawn_boss_1(ct, btb_core::engine::Vec3::ZERO, true, true); println!("SKIN {k} {:?} spawned {:?}", ct, g.map(|g| g.name.clone())); }
                    }
                    if t == 2 || t == 30 || t == 90 || t == v[1] - 1 {
                        if let Some(b) = GameController::instance().and_then(|g| g.current_boss_ref.clone()) {
                            let root = btb_core::engine::Gc::clone(&b.base.game_object());
                            let rbs = root.get_components_in_children::<btb_core::engine::physics::Rigidbody>(true);
                            let body = rbs.iter().find(|r| r.base.game_object().name == "body").map(|r| r.base.game_object().transform.position()).unwrap_or_default();
                            let parts: Vec<String> = rbs.iter().map(|r| { let go = r.base.game_object(); let d = go.transform.position() - body;
                                let rz = go.transform.rotation().to_euler(glam::EulerRot::XYZ).2.to_degrees(); format!("{}({:+.2},{:+.2} {:+.0}d){}", go.name, d.x, d.y, rz, if r.is_kinematic { "K" } else { "" }) }).collect();
                            let nj = root.get_components_in_children::<btb_core::engine::physics::ConfigurableJoint>(true).len();
                            println!("SKIN {k} {:?} t{t} body ({:.2},{:.2}) scale {:.2} joints {nj}: {}", ct, body.x, body.y, root.transform.lossy_scale().x, parts.join(" "));
                        }
                    }
                }
            }
        }
        if let Ok(spec) = std::env::var("PROBE_BOSSES") {
            use btb_core::btb1::assembly_c_sharp::{costume_type::CostumeType, play_scene_controller::PlaySceneController, game_controller::GameController};
            let v: Vec<u32> = spec.split(',').filter_map(|s| s.trim().parse().ok()).collect();
            if v.len() == 2 && f >= v[0] {
                let (k, t) = ((f - v[0]) / v[1], (f - v[0]) % v[1]);
                if k < 10 {
                    let ct = CostumeType::from_i32(k as i32);
                    if t == 0 {
                        let psc = btb_core::engine::scene::world().objects.iter().find_map(|o| o.get_component::<PlaySceneController>());
                        if let Some(p) = psc { let g = p.spawn_boss_1(ct, btb_core::engine::Vec3::ZERO, true, true); println!("BOSS {k} {:?} spawned {:?}", ct, g.map(|g| g.name.clone())); }
                    }
                    if t == 30 {
                        if let Some(b) = GameController::instance().and_then(|g| g.current_boss_ref.clone()) {
                            let root = btb_core::engine::Gc::clone(&b.base.game_object());
                            println!("BOSS {k} {:?} root '{}' at {:?}", ct, root.name, root.transform.position());
                            for r in root.get_components_in_children::<btb_core::engine::render::MeshRenderer>(true) {
                                let go = r.base.game_object();
                                let mesh = go.get_component::<btb_core::engine::builtin::MeshFilter>().and_then(|m| m.mesh.clone()).or(r.mesh.clone());
                                let (nv, uvr) = mesh.as_ref().map(|m| { let (mut lo, mut hi) = ([9f32; 2], [-9f32; 2]); for u in &m.uv { for i in 0..2 { lo[i] = lo[i].min(u[i]); hi[i] = hi[i].max(u[i]); } } (m.vertices.len(), format!("uv ({:.3},{:.3})-({:.3},{:.3})", lo[0], lo[1], hi[0], hi[1])) }).unwrap_or((0, "no mesh".into()));
                                let mats: Vec<String> = r.materials.iter().map(|m| format!("{}[{}]", m.name, m.textures.iter().flatten().map(|t| format!("{} {}x{}", t.name, t.width, t.height)).collect::<Vec<_>>().join("+"))).collect();
                                let p = go.transform.position();
                                if let Some(m) = mesh.as_ref() { println!("   corners '{}' {:?}", go.name, m.vertices.iter().zip(m.uv.iter()).map(|(v, t)| format!("({:.2},{:.2})->({:.3},{:.3})", v.x, v.y, t[0], t[1])).collect::<Vec<_>>()); }
                                println!("   part '{}' active {} en {} pos ({:.2},{:.2},{:.2}) scale {:?} verts {} {} mats {:?}", go.name, go.active_in_hierarchy(), r.base.enabled, p.x, p.y, p.z, go.transform.lossy_scale(), nv, uvr, mats);
                            }
                        }
                    }
                }
            }
        }        if let Ok(spec) = std::env::var("PROBE_ALLWEAPONS") {
            use btb_core::btb1::assembly_c_sharp::{game_controller::GameController, boss_controller::BossController, weapon_type::WeaponType};
            thread_local! { static W0: std::cell::Cell<(f32, f32, f32)> = std::cell::Cell::new((0.0, 0.0, 0.0)); }
            let v: Vec<u32> = spec.split(',').filter_map(|s| s.trim().parse().ok()).collect();
            if v.len() == 4 && f >= v[0] {
                let (k, t) = ((f - v[0]) / v[1], (f - v[0]) % v[1]);
                let id = v[2] + k;
                let boss_hp = || btb_core::engine::scene::find("Joe_McLovin(Clone)").and_then(|g| g.get_component::<BossController>()).map(|b| b.current_hp).unwrap_or(-1.0);
                let raw = unsafe { &mut *btb_core::jg_input_ptr() };
                if id <= v[3] {
                    if t == 0 {
                        if let Some(g) = GameController::instance() {
                            use btb_core::btb1::assembly_c_sharp::play_scene_controller::PlaySceneController;
                            let psc = btb_core::engine::scene::world().objects.iter().find_map(|o| o.get_component::<PlaySceneController>());
                            let w = WeaponType::from_i32(id as i32);
                            match psc { Some(p) => p.select_weapon(w), None => g.set_current_weapon(w) }
                            println!("WPNSTART {id} {:?} now {:?}", w, g.current_weapon());
                        }
                        W0.with(|c| c.set((0.0, 0.0, boss_hp())));
                    }
                    let at_body = || {
                        let cam = btb_core::engine::render::Camera::main()?; let b = btb_core::engine::scene::find("body")?;
                        let sp = cam.world_to_screen_point(b.transform.position());
                        Some((sp.x * 854.0 / 1280.0, (720.0 - sp.y) * 480.0 / 720.0))
                    };
                    let hold_end = v[1] * 55 / 100;
                    if t == 10 { if let Some((x, y)) = at_body() { W0.with(|c| { let h = c.get().2; c.set((x, y, h)) }); } }
                    if t >= 10 && t <= hold_end {
                        let (x, y, _) = W0.with(|c| c.get());
                        let s = (t - 10) as f32 / (hold_end - 10).max(1) as f32;
                        raw.touch = 1; raw.tx = x + 60.0 * s; raw.ty = y - 20.0 * s;
                    } else if t == hold_end + 1 { raw.touch = 0; }
                    for tap in [hold_end + 12, hold_end + 24, hold_end + 36] {
                        if t == tap { if let Some((x, y)) = at_body() { raw.touch = 1; raw.tx = x; raw.ty = y; } }
                        if t == tap + 2 { raw.touch = 0; }
                    }
                    if t == v[1] - 1 {
                        raw.touch = 0;
                        let h0 = W0.with(|c| c.get().2);
                        println!("WPN {id} {:?} hp {} -> {}", WeaponType::from_i32(id as i32), h0, boss_hp());
                        // Bodies that fell through the floor (or flew far off) during this weapon.
                        let lost: Vec<String> = btb_core::engine::scene::world().objects.iter()
                            .filter(|o| o.active_in_hierarchy() && o.get_component::<btb_core::engine::physics::Rigidbody>().map(|r| !r.is_kinematic).unwrap_or(false))
                            .filter_map(|o| { let p = o.transform.position(); (p.y < -4.0 || p.x.abs() > 25.0).then(|| format!("{}({:.1},{:.1})", o.name, p.x, p.y)) })
                            .take(8).collect();
                        if !lost.is_empty() { println!("LOST {id} {:?}: {}", WeaponType::from_i32(id as i32), lost.join(" ")); }
                    }
                }
            }
        }        if let Ok(spec) = std::env::var("PROBE_DRAG") {
            for d in spec.split(';') {
                let v: Vec<f32> = d.split(',').filter_map(|s| s.trim().parse().ok()).collect();
                if v.len() < 4 { continue; }
                let hold = v.get(4).copied().unwrap_or(0.0) as u32;
                let (s, len) = (v[0] as u32, v[1].max(1.0) as u32 + hold);
                let raw = unsafe { &mut *btb_core::jg_input_ptr() };
                if f == s {
                    let cam = btb_core::engine::render::Camera::main();
                    let body = btb_core::engine::scene::find("body");
                    if let (Some(cam), Some(b)) = (cam, body) {
                        let sp = cam.world_to_screen_point(b.transform.position());
                        DRAG0.with(|c| c.set((sp.x * 854.0 / 1280.0, (720.0 - sp.y) * 480.0 / 720.0)));
                        println!("      drag start f{f} at gamepad {:?}", DRAG0.with(|c| c.get()));
                    }
                }
                if f >= s && f <= s + len {
                    let (x0, y0) = DRAG0.with(|c| c.get());
                    let t = (f - s).saturating_sub(hold) as f32 / (len - hold) as f32;
                    raw.touch = 1; raw.tx = x0 + v[2] * t; raw.ty = y0 + v[3] * t;
                } else if f == s + len + 1 { raw.touch = 0; }
            }
        }
        // PROBE_DRAGAT="start,frames,x0,y0,dx,dy": a finger at gamepad (x0,y0) moving by (dx,dy) over `frames`,
        // released the frame after. PROBE_SCROLLLOG: each frame, scrollPos of the active UIScrollLists that changed.
        // PROBE_SHAKE="start,frames,x0,y0,amp,period": a finger held at gamepad (x0,y0) shaken left/right by
        // +-amp px with the given period (frames), released after; prints the dragged melee weapon's speed and spin.
        if let Ok(spec) = std::env::var("PROBE_SHAKE") {
            let v: Vec<f32> = spec.split(',').filter_map(|s| s.trim().parse().ok()).collect();
            if v.len() == 6 {
                let raw = unsafe { &mut *btb_core::jg_input_ptr() };
                let (s, n) = (v[0] as u32, v[1].max(1.0) as u32);
                // x0 < 0: grab the object named PROBE_SHAKEOBJ (default MaceHandle) where the camera shows it.
                if f == s {
                    let mut p0 = (v[2], v[3]);
                    if v[2] < 0.0 {
                        let nm = std::env::var("PROBE_SHAKEOBJ").unwrap_or_else(|_| "MaceHandle".into());
                        if let (Some(cam), Some(o)) = (btb_core::engine::render::Camera::main(), btb_core::engine::scene::find(&nm)) {
                            let sp = cam.world_to_screen_point(o.transform.position());
                            p0 = (sp.x * 854.0 / 1280.0, (720.0 - sp.y) * 480.0 / 720.0);
                        }
                    }
                    DRAG0.with(|c| c.set(p0));
                    println!("SHAKE grab at gamepad {:?}", p0);
                }
                if f >= s && f <= s + n {
                    let (x0, y0) = DRAG0.with(|c| c.get());
                    raw.touch = 1;
                    // Lift to mid-screen (y 220) over the first 20 frames, shaking only after that.
                    let k = ((f - s).saturating_sub(4) as f32 / 20.0).min(1.0);
                    let ph = (f - s).saturating_sub(24) as f32;
                    raw.tx = x0 + v[4] * (std::f32::consts::TAU * ph / v[5]).sin();
                    raw.ty = y0 + (220.0 - y0) * k;
                }
                if f == s + n + 1 { raw.touch = 0; }
                if f >= s && f <= s + n + 120 && f % 3 == 0 {
                    for g in btb_core::engine::scene::world().objects.iter() {
                        if !g.active_in_hierarchy() { continue; }
                        let Some(rb) = g.get_component::<btb_core::engine::physics::Rigidbody>() else { continue };
                        if g.name != "Rigidbody dragger" && (rb.is_kinematic || g.tag == "BodyPart" || g.name.ends_with("Joint") || rb.velocity.length() < 0.05) { continue; }
                        if g.name == "Rigidbody dragger" {
                            let sj = g.get_component::<btb_core::engine::physics::joints::SpringJoint>();
                            if let Some(sj) = sj { println!("  dragger spring {} damper {} anchor {:?} conn {:?}", sj.spring, sj.damper, sj.anchor, sj.connected_body.as_ref().map(|b| b.base.game_object().name.clone())); }
                            println!("  rapier dragger {} handle {}", btb_core::engine::physics::debug_body("Rigidbody dragger"), btb_core::engine::physics::debug_body("MaceHandle"));
                        }
                        let p = g.transform.position();
                        println!("SHAKE f{f} touch {:.0} '{}' pos ({:.2},{:.2}) v {:.1} w {:.1}", raw.tx, g.name, p.x, p.y, rb.velocity.length(), rb.angular_velocity.length());
                    }
                }
            }
        }
        if let Ok(spec) = std::env::var("PROBE_DRAGAT") {
            let v: Vec<f32> = spec.split(',').filter_map(|s| s.trim().parse().ok()).collect();
            if v.len() == 6 {
                let raw = unsafe { &mut *btb_core::jg_input_ptr() };
                let (s, n) = (v[0] as u32, v[1].max(1.0) as u32);
                if f >= s && f <= s + n { let t = (f - s) as f32 / n as f32; raw.touch = 1; raw.tx = v[2] + v[4] * t; raw.ty = v[3] + v[5] * t; }
                if f == s + n + 1 { raw.touch = 0; }
            }
        }
        // PROBE_OPENMENU=frame: HUD.OpenMenu() (what the menu button does).
        if std::env::var("PROBE_OPENMENU").ok().and_then(|s| s.parse::<u32>().ok()) == Some(f) {
            use btb_core::btb1::assembly_c_sharp::hud::HUD;
            match btb_core::engine::scene::find_objects_of_type::<HUD>().first() { Some(h) => { h.open_menu(); println!("      menu opened f{f}"); } None => println!("      no HUD") }
        }
        // PROBE_WHEEL="frame,notches,x,y;...": the PC wheel turned at GamePad (x,y) on that frame (cursor kept there).
        if let Ok(spec) = std::env::var("PROBE_WHEEL") {
            let e = unsafe { &mut *btb_core::jg_ext_input_ptr() };
            e.scroll = 0.0;
            for d in spec.split(';') {
                let v: Vec<f32> = d.split(',').filter_map(|s| s.trim().parse().ok()).collect();
                if v.len() == 4 { e.cursor = [v[2], v[3]]; if f == v[0] as u32 { e.scroll = v[1]; } }
            }
        }
        // PROBE_PARTMAT: each legacy particle renderer's materials (shader, blend, textures), once per object name.
        if std::env::var("PROBE_PARTMAT").is_ok() {
            thread_local! { static SEEN2: std::cell::RefCell<std::collections::HashSet<String>> = std::cell::RefCell::new(Default::default()); }
            for r in btb_core::engine::particles::renderers() {
                let g = r.base.game_object();
                let Some(ps) = g.get_component::<btb_core::engine::particles::ParticleSystem>() else { continue };
                if ps.particle_count() == 0 || !SEEN2.with(|s| s.borrow_mut().insert(g.name.clone())) { continue; }
                match &r.material {
                    Some(m) => {
                        let tex: Vec<String> = m.textures.iter().map(|t| t.as_ref().map(|t| format!("{} {}x{} id{}", t.name, t.width, t.height, t.host_id)).unwrap_or_else(|| "-".into())).collect();
                        println!("      shuriken f{f} '{}': n {} mat '{}' shader {} blend {:?} tex {:?} params {:?}", g.name, ps.particle_count(), m.name, m.shader, m.blend, tex, &m.params[..m.params.len().min(2)]);
                    }
                    None => println!("      shuriken f{f} '{}': n {} NO MATERIAL", g.name, ps.particle_count()),
                }
            }
            thread_local! { static SEEN: std::cell::RefCell<std::collections::HashSet<String>> = std::cell::RefCell::new(Default::default()); }
            for r in btb_core::engine::legacy_particles::renderers() {
                let g = r.base.game_object();
                let key = format!("{}/{}", g.transform.parent().map(|p| p.game_object().name.clone()).unwrap_or_default(), g.name);
                if let Some(em) = g.get_component::<btb_core::engine::legacy_particles::ParticleEmitter>() {
                    if let Some(p) = em.particles().first() {
                        if SEEN.with(|s| s.borrow_mut().insert(format!("{key}#p"))) {
                            println!("      particle f{f} '{key}': n {} color {:?} size {} energy {}/{} rot {} mode {:?} maxsize {}", em.particles().len(), p.color, p.size, p.energy, p.start_energy, p.rotation, r.particle_render_mode, r.max_particle_size);
                            if let Some(a) = g.get_component::<btb_core::engine::legacy_particles::ParticleAnimator>() { println!("        animator colors {:?} animate {}", a.color_animation, a.does_animate_color); }
                        }
                    }
                }
                if !SEEN.with(|s| s.borrow_mut().insert(key.clone())) { continue; }
                for m in &r.materials {
                    let tex: Vec<String> = m.textures.iter().map(|t| t.as_ref().map(|t| format!("{} {}x{} id{}", t.name, t.width, t.height, t.host_id)).unwrap_or_else(|| "-".into())).collect();
                    println!("      partmat f{f} '{key}': mat '{}' shader {} blend {:?} params0 {:?} tex {:?}", m.name, m.shader, m.blend, m.params.first(), tex);
                }
            }
        }
        // PROBE_TOGGLECOL="name,from,every": from that frame on, every `every` frames, the named object's collider
        // gets `enabled = false; enabled = true;` (what ScytheWeaponScript.OnTriggerEnter does to what it hits).
        if let Ok(spec) = std::env::var("PROBE_TOGGLECOL") {
            let v: Vec<&str> = spec.split(',').collect();
            if v.len() == 3 {
                let (from, every) = (v[1].parse::<u32>().unwrap_or(0), v[2].parse::<u32>().unwrap_or(1).max(1));
                if f >= from && (f - from) % every == 0 {
                    let gos: Vec<_> = btb_core::engine::scene::world().objects.iter().filter(|g| (g.name == v[0] || (v[0] == "*BodyPart" && g.tag == "BodyPart")) && g.active_in_hierarchy()).cloned().collect();
                    for g in gos {
                        for s in g.comps.clone() {
                            if let Some(c) = btb_core::engine::gc::Gc::<btb_core::engine::physics::Collider>::from_any(&s.any) { c.set_enabled(false); c.set_enabled(true); if f == from { println!("      toggled collider on '{}' f{f}", g.name); } }
                        }
                    }
                }
            }
        }
        // PROBE_KILLALERT=frame: destroy open alert panels (what their OK button does).
        if std::env::var("PROBE_KILLALERT").ok().and_then(|s| s.parse::<u32>().ok()) == Some(f) {
            let gos: Vec<_> = btb_core::engine::scene::world().objects.iter().filter(|g| g.name.starts_with("AlertPanel") && g.active_in_hierarchy()).cloned().collect();
            for g in gos { println!("      closed alert '{}'", g.name); btb_core::engine::scene::destroy(&g); }
        }
        if std::env::var("PROBE_SCROLLLOG").is_ok() {
            use btb_core::btb1::assembly_c_sharp::ui_scroll_list::UIScrollList;
            thread_local! { static LAST: std::cell::RefCell<std::collections::HashMap<String, f32>> = std::cell::RefCell::new(Default::default()); }
            for l in btb_core::engine::scene::find_objects_of_type::<UIScrollList>() {
                let g = l.base.game_object();
                if !g.active_in_hierarchy() { continue; }
                let (pos, sc, th) = (l.scroll_pos, l.is_scrolling, l.drag_threshold);
                let key = g.name.clone();
                let changed = LAST.with(|m| { let mut m = m.borrow_mut(); let c = m.get(&key).map(|p| (p - pos).abs() > 1e-5).unwrap_or(true); m.insert(key.clone(), pos); c });
                let watch = std::env::var("PROBE_SCROLLWATCH").ok().map(|w| key.contains(&w)).unwrap_or(false);
                if watch && f == 399 {
                    // Where the list's collider is on screen, through every camera that sees its layer.
                    let col = g.get_component::<btb_core::engine::physics::Collider>().and_then(|c| match c.shape { btb_core::engine::physics::ColliderShape::Box { center, size } => Some((center, size, c.base.enabled, c.is_trigger)), _ => None });
                    println!("      list layer {} collider {:?}", g.layer, col);
                    for cam in btb_core::engine::scene::find_objects_of_type::<btb_core::engine::render::Camera>() {
                        if cam.culling_mask & (1 << g.layer) == 0 { continue; }
                        let w = g.transform.local_to_world();
                        let (c, s) = col.map(|c| (c.0, c.1)).unwrap_or_default();
                        let a = cam.world_to_screen_point(w.transform_point3(c - s * 0.5));
                        let b = cam.world_to_screen_point(w.transform_point3(c + s * 0.5));
                        println!("      cam '{}' depth {} sees list collider screen {:?} .. {:?}", cam.base.game_object().name, cam.depth, a, b);
                    }
                }
                if watch && (400..=403).contains(&f) {
                    use btb_core::btb1::assembly_c_sharp::ui_manager::UIManager;
                    if let Some(um) = UIManager::instance() {
                        for (i, p) in um.pointers.iter().enumerate().filter(|(_, p)| p.active || p.evt != btb_core::btb1::assembly_c_sharp::pointer_info::POINTER_INFO_INPUT_EVENT::NO_CHANGE) {
                            let hits = btb_core::engine::physics::raycast_all(p.ray.origin, p.ray.direction, p.ray_depth, p.layer_mask, btb_core::engine::physics::QueryTriggerInteraction::UseGlobal);
                            println!("      press f{f} ptr {i} evt {:?} type {:?} ray {:?} depth {} mask {:#x} hits {:?} target {:?}", p.evt, p.type_, p.ray, p.ray_depth, p.layer_mask,
                                hits.iter().map(|h| { let g = h.collider.base.game_object(); let mut path = g.name.clone(); let mut t = g.transform.parent();
                                    while let Some(p) = t { path = format!("{}/{}", p.game_object().name, path); t = p.parent(); }
                                    (path, h.distance, g.transform.lossy_scale(), h.collider.shape) }).collect::<Vec<_>>(),
                                p.target_obj.as_ref().map(|t| t.clone().game_object().map(|g| g.name.clone())));
                        }
                    }
                }
                if watch && (f % 10 == 0) {
                    use btb_core::btb1::assembly_c_sharp::ui_manager::UIManager;
                    if let Some(um) = UIManager::instance() {
                        let p = um.pointers.first();
                        println!("      uim f{f}: ptrs {} evt {:?} active {:?} target {:?} dev {:?} orient {:?} view {:?}", um.pointers.len(), p.map(|p| p.evt), p.map(|p| p.active),
                            p.and_then(|p| p.target_obj.as_ref().map(|t| t.clone().game_object().map(|g| g.name.clone()))), p.map(|p| p.device_pos), l.orientation, l.viewable_area);
                    }
                }
                if changed || watch { println!("      scroll f{f} '{}' pos {:.4} scrolling {} threshold {} wheelf {} delta {:.4} inertia {:.4} enabled {} touch {:?}", key, pos, sc, th, l.scroll_wheel_factor, l.scroll_delta, l.scroll_inertia, l.m_control_is_enabled, unsafe { let r = &*btb_core::jg_input_ptr(); (r.touch, r.tx, r.ty) }); }
            }
        }
        if let Ok(spec) = std::env::var("PROBE_TAP") {
            let raw = unsafe { &mut *btb_core::jg_input_ptr() };
            for d in spec.split(';') {
                let v: Vec<f32> = d.split(',').filter_map(|s| s.trim().parse().ok()).collect();
                if v.len() < 3 { continue; }
                if f == v[0] as u32 { raw.touch = 1; raw.tx = v[1]; raw.ty = v[2]; }
                if f == v[0] as u32 + 2 { raw.touch = 0; }
            }
        }
        // PROBE_TAPBOSS="frame;frame...": a 2-frame touch on the boss's head where the main camera shows it.
        if let Ok(spec) = std::env::var("PROBE_TAPBOSS") {
            let raw = unsafe { &mut *btb_core::jg_input_ptr() };
            for fr in spec.split(';').filter_map(|s| s.trim().parse::<u32>().ok()) {
                if f == fr {
                    if let (Some(cam), Some(h)) = (btb_core::engine::render::Camera::main(), btb_core::engine::scene::find("head")) {
                        let sp = cam.world_to_screen_point(h.transform.position());
                        let off: f32 = std::env::var("PROBE_TAPOFF").ok().and_then(|s| s.parse().ok()).unwrap_or(0.0);
                        raw.touch = 1; raw.tx = sp.x * 854.0 / 1280.0 + off; raw.ty = (720.0 - sp.y) * 480.0 / 720.0;
                        println!("      tap boss f{f} at gamepad ({}, {})", raw.tx, raw.ty);
                    }
                }
                if f == fr + 2 { raw.touch = 0; }
            }
        }
        btb_core::jg_tick(1.0 / 60.0);
        // PROBE_RENDER: also build the frame's draw list (engine::render; the native host drops it) so the
        // prof line every 600 frames includes render cost and culling counts.
        if std::env::var("PROBE_RENDER").is_ok() { btb_core::engine::render(); }
        // PROBE_SWIPE="frame,dx,dy,steps;...": touch at the head's screen spot + (dx,dy) gamepad px, rest 1 frame,
        // move straight toward the head spot over `steps` frames, release (an aimed throw).
        if let Ok(spec) = std::env::var("PROBE_SWIPE") {
            let raw = unsafe { &mut *btb_core::jg_input_ptr() };
            for d in spec.split(';') {
                let v: Vec<f32> = d.split(',').filter_map(|s| s.trim().parse().ok()).collect();
                if v.len() < 4 { continue; }
                let (f0, steps) = (v[0] as u32, v[3].max(1.0) as u32);
                if f == f0 {
                    if let (Some(cam), Some(h)) = (btb_core::engine::render::Camera::main(), btb_core::engine::scene::find("head")) {
                        let sp = cam.world_to_screen_point(h.transform.position());
                        SWIPE0.with(|s| s.set((sp.x * 854.0 / 1280.0, (720.0 - sp.y) * 480.0 / 720.0)));
                    }
                }
                if f >= f0 && f <= f0 + 1 + steps {
                    let (hx, hy) = SWIPE0.with(|s| s.get());
                    let k = if f <= f0 + 1 { 0.0 } else { (f - f0 - 1) as f32 / steps as f32 };
                    raw.touch = 1; raw.tx = hx + v[1] * (1.0 - k); raw.ty = hy + v[2] * (1.0 - k);
                }
                if f == f0 + 2 + steps { raw.touch = 0; println!("      swipe f{f0} released at ({}, {})", raw.tx, raw.ty); }
            }
        }
        // PROBE_CLOCKJUMP="frame,secs": at that frame move the clock (BTB_CLOCK_OFFSET_SECS) and send the game to
        // the background and back (OnApplicationPause true, then false next frame), like switching apps overnight.
        if let Ok(spec) = std::env::var("PROBE_CLOCKJUMP") {
            let v: Vec<i64> = spec.split(',').filter_map(|s| s.trim().parse().ok()).collect();
            if v.len() == 2 {
                if f as i64 == v[0] { std::env::set_var("BTB_CLOCK_OFFSET_SECS", v[1].to_string()); btb_core::jg_app_pause(1); println!("      clock +{}s, paused f{f}", v[1]); }
                if f as i64 == v[0] + 1 { btb_core::jg_app_pause(0); println!("      resumed f{f}"); }
            }
        }
        // PROBE_WEAPON="frame,weaponTypeId": GameController.CurrentWeapon at that frame (0 = Handgun).
        if let Ok(spec) = std::env::var("PROBE_WEAPON") {
            let v: Vec<i32> = spec.split(',').filter_map(|s| s.trim().parse().ok()).collect();
            if v.len() == 2 && f as i32 == v[0] {
                if let Some(g) = btb_core::btb1::assembly_c_sharp::game_controller::GameController::instance() {
                    // PlaySceneController.SelectWeapon (what the weapon menu calls), not just the field.
                    use btb_core::btb1::assembly_c_sharp::play_scene_controller::PlaySceneController;
                    let psc = btb_core::engine::scene::world().objects.iter().find_map(|o| o.get_component::<PlaySceneController>());
                    let w = btb_core::btb1::assembly_c_sharp::weapon_type::WeaponType::from_i32(v[1]);
                    match psc { Some(p) => p.select_weapon(w), None => { println!("      no PlaySceneController"); g.set_current_weapon(w); } }
                    println!("      weapon -> {:?} f{f}", g.current_weapon());
                }
            }
        }
        // PROBE_TAPOBJ="frame;object;camera": a 3-frame touch on that object where that camera shows it.
        if let Ok(all) = std::env::var("PROBE_TAPOBJ") { for spec in all.split('|') {
            let raw = unsafe { &mut *btb_core::jg_input_ptr() };
            let v: Vec<&str> = spec.split(';').collect();
            if v.len() == 3 {
                let f0: u32 = v[0].parse().unwrap_or(0);
                if f == f0 {
                    let cam = if v[2] == "main" { btb_core::engine::render::Camera::main() } else { btb_core::engine::scene::find(v[2]).and_then(|g| g.get_component::<btb_core::engine::render::Camera>()) };
                    if let (Some(cam), Some(o)) = (cam, btb_core::engine::scene::find(v[1])) {
                        let sp = cam.world_to_screen_point(o.transform.position());
                        raw.touch = 1; raw.tx = sp.x * 854.0 / 1280.0; raw.ty = (720.0 - sp.y) * 480.0 / 720.0;
                        println!("      tap '{}' f{f} at gamepad ({}, {})", v[1], raw.tx, raw.ty);
                    } else { println!("      tap '{}' f{f}: object or camera not found", v[1]); }
                }
                if f > f0 && f < f0 + 3 { raw.touch = 1; }
                if f == f0 + 3 { raw.touch = 0; }
            }
        } }
        // PROBE_LIST="frame;substr": active objects whose name contains substr (case-insensitive), with positions.
        if let Ok(all) = std::env::var("PROBE_LIST") { for spec in all.split('|') {
            let mut it = spec.splitn(2, ';');
            if it.next().and_then(|s| s.parse::<u32>().ok()) == Some(f) {
                let sub = it.next().unwrap_or("").to_lowercase();
                for g in btb_core::engine::scene::world().objects.iter() {
                    if !g.active_in_hierarchy() || !g.name.to_lowercase().contains(&sub) { continue; }
                    let par = g.transform.parent().map(|p| p.game_object().name.clone()).unwrap_or_default();
                    let r = g.transform.rotation();
                    println!("      list f{f}: '{}' at {:?} scale {:?} |q| {:.3} parent '{}'", g.name, g.transform.position(), g.transform.lossy_scale(), (r.x*r.x + r.y*r.y + r.z*r.z + r.w*r.w).sqrt(), par);
                    if let Some(rb) = g.get_component::<btb_core::engine::physics::Rigidbody>() { println!("        rb: vel {:?} mass {} drag {} grav {} kin {}", rb.velocity, rb.mass, rb.drag, rb.use_gravity, rb.is_kinematic); }
                }
            }
        } }
        // PROBE_STATE=N: every N frames, coins and the boss's currentHP / bossState.
        if let Some(n) = std::env::var("PROBE_STATE").ok().and_then(|s| s.parse::<u32>().ok()) {
            if n > 0 && f % n == 0 {
                use btb_core::btb1::assembly_c_sharp::{game_controller::GameController, boss_controller::BossController};
                let coins = GameController::instance().map(|g| (g.coins(), g.save_file.as_ref().map(|s| s.total_coins_earnt)));
                let boss = btb_core::engine::scene::find("Joe_McLovin(Clone)").and_then(|g| g.get_component::<BossController>());
                println!("      state f{f}: coins {:?} hp {:?} bossState {:?}", coins, boss.as_ref().map(|b| b.current_hp), boss.as_ref().map(|b| b.boss_state));
                if let Some(g) = GameController::instance() { let sf = g.save_file.clone();
                    println!("      events f{f}: now {:?} sale {:?}..{:?} on {} | crown {:?} push {:?} | daily last {:?} days {:?} reward {}", btb_core::btb1::compat_p14::now(), sf.as_ref().map(|s| s.sales_begin_time.clone()), sf.as_ref().map(|s| s.sales_end_time.clone()), g.is_sales_on, boss.as_ref().map(|b| b.has_crown), boss.as_ref().map(|b| b.push_coin_reward), sf.as_ref().map(|s| s.last_daily_reward_date.clone()), sf.as_ref().map(|s| s.played_consective_days), g.reward_coins); }
            }
        }
        // PROBE_BOUNDS="frame;path,path": world bounds centers of those renderers and their distances to the camera
        // that draws them (HUD Camera_IPHONE by default, env PROBE_CAM).
        if let Ok(spec) = std::env::var("PROBE_BOUNDS") {
            let mut it = spec.splitn(2, ';');
            let fr: u32 = it.next().and_then(|s| s.parse().ok()).unwrap_or(0);
            if f == fr {
                let camname = std::env::var("PROBE_CAM").unwrap_or_else(|_| "HUD Camera_IPHONE".into());
                let cam = btb_core::engine::scene::find(&camname);
                if let Some(c) = &cam {
                    let cc = c.get_component::<btb_core::engine::render::Camera>();
                    println!("      cam '{camname}' pos {:?} ortho {:?}", c.transform.position(), cc.map(|c| c.orthographic));
                }
                for n in it.next().unwrap_or("").split(',') {
                    let Some(g) = btb_core::engine::scene::find(n) else { println!("      bounds {n}: not found"); continue };
                    let Some(r) = g.get_component::<btb_core::engine::render::MeshRenderer>() else { continue };
                    let Some(m) = r.current_mesh() else { println!("      bounds {n}: no mesh"); continue };
                    let wc = g.transform.local_to_world().transform_point3((m.bounds_min + m.bounds_max) * 0.5);
                    let cp = cam.as_ref().map(|c| c.transform.position()).unwrap_or_default();
                    println!("      bounds {n}: center {wc:?} dz {:.4} dist {:.4} verts {} mat {:?}", wc.z - cp.z, (wc - cp).length(), m.vertices.len(),
                        r.materials.iter().map(|m| (m.render_queue, m.shader_name.clone())).collect::<Vec<_>>());
                }
            }
        }
        // PROBE_TEXWATCH: every frame, the active renderers drawing with no _MainTex (they show plain white),
        // printed when the set changes, plus the boss parts' texture names when they change.
        if std::env::var("PROBE_TEXWATCH").is_ok() {
            thread_local! { static PREV: std::cell::RefCell<String> = const { std::cell::RefCell::new(String::new()) }; }
            let mut v: Vec<String> = Vec::new();
            for r in btb_core::engine::scene::find_objects_of_type::<btb_core::engine::render::MeshRenderer>() {
                let g = r.base.game_object();
                if !g.active_in_hierarchy() || !r.base.enabled { continue; }
                let tex0: Vec<String> = r.materials.iter().map(|m| m.textures.first().and_then(|t| t.as_ref().map(|t| format!("{}#{}", t.name, t.m().gpu_id()))).unwrap_or_else(|| "NONE".into())).collect();
                let bossy = ["head", "body", "leftHand", "rightHand", "leftFoot", "rightFoot"].contains(&g.name.as_str());
                if bossy || tex0.iter().any(|t| t == "NONE") { v.push(format!("{}:{}", g.name, tex0.join("/"))); }
            }
            v.sort();
            let s = v.join(" ");
            PREV.with(|p| if *p.borrow() != s { println!("      texwatch f{f}: {s}"); *p.borrow_mut() = s; });
        }
        // PROBE_BRIGHT=frame: GameController.ShowBrightLight(0.8, 0.001, 0.2, 0.001) (Scythe/claw hits), then for 15
        // frames the brightLight and boss parts: mesh, first vertex colour, material, world z.
        if let Some(fr) = std::env::var("PROBE_BRIGHT").ok().and_then(|s| s.parse::<u32>().ok()) {
            if f == fr {
                if let Some(gc) = btb_core::btb1::assembly_c_sharp::game_controller::GameController::instance() { gc.show_bright_light(0.8, 0.001, 0.2, 0.001); println!("      bright: shown f{f}"); }
            }
            if f == fr + 1 {
                for c in btb_core::engine::scene::find_objects_of_type::<btb_core::engine::render::Camera>() {
                    let g = c.base.game_object();
                    println!("      cam '{}' depth {} mask {:x} clear {} ortho {} size {} pos {:?} en {} active {}", g.name, c.depth, c.culling_mask, c.clear_flags, c.orthographic, c.orthographic_size, g.transform.position(), c.base.enabled, g.active_in_hierarchy());
                }
                let mut n = 0;
                for r in btb_core::engine::scene::find_objects_of_type::<btb_core::engine::render::MeshRenderer>() {
                    let g = r.base.game_object();
                    if !g.active_in_hierarchy() || !r.base.enabled { continue; }
                    let p = g.transform.position();
                    if p.z > -0.4 && n < 40 {
                        n += 1;
                        println!("      rend '{}' layer {} z {:.2} queue {:?}", g.name, g.layer, p.z, r.materials.iter().map(|m| (m.render_queue, m.shader_name.clone())).collect::<Vec<_>>());
                    }
                }
            }
            if f >= fr && f < fr + 3 {
                for n in ["brightLight", "head", "body", "leftHand", "rightHand", "leftFoot"] {
                    let Some(g) = btb_core::engine::scene::find(n) else { println!("      bright f{f} {n}: not found"); continue };
                    let Some(r) = g.get_component::<btb_core::engine::render::MeshRenderer>() else { println!("      bright f{f} {n}: no renderer"); continue };
                    let m = r.current_mesh();
                    println!("      bright f{f} {n}: en {} active {} mesh {:?} col0 {:?} nverts {} mats {:?} z {:.3}", r.base.enabled, g.active_in_hierarchy(),
                        m.as_ref().map(|m| m.addr()), m.as_ref().and_then(|m| m.colors.first().copied()), m.as_ref().map(|m| m.vertices.len()).unwrap_or(0),
                        r.materials.iter().map(|m| (m.addr(), m.shader_name.clone(), m.textures.iter().map(|t| t.as_ref().map(|t| t.name.clone())).collect::<Vec<_>>())).collect::<Vec<_>>(),
                        g.transform.position().z);
                }
            }
        }
        if let Ok(names) = std::env::var("PROBE_ACTIVE") {
            if (f + 1) % 60 == 0 {
                let live: Vec<String> = names.split(',').map(|n| format!("{n}={}", btb_core::engine::scene::find(n).is_some())).collect();
                println!("      active f{}: {}", f + 1, live.join(" "));
            }
        }
        if f + 1 < from { continue; }
        let mut line = format!("f{:>4}", f + 1);
        for n in &names {
            match btb_core::engine::scene::find(n) {
                Some(g) => {
                    let p = g.transform.position();
                    let rb = g.get_component::<btb_core::engine::physics::Rigidbody>();
                    let v = rb.as_ref().map(|r| r.get_point_velocity(p)).unwrap_or_default();
                    let k = rb.as_ref().map(|r| if r.is_kinematic { "K" } else if r.is_sleeping() { "S" } else { "" }).unwrap_or("-");
                    let rz = g.transform.rotation().to_euler(glam::EulerRot::XYZ); let w = rb.as_ref().map(|r| r.angular_velocity).unwrap_or_default();
                    line += &format!(" | {n} ({:.2},{:.2},{:.2}) v({:.1},{:.1}){k} rot({:.0},{:.0},{:.0}) w({:.1},{:.1},{:.1})", p.x, p.y, p.z, v.x, v.y, rz.0.to_degrees(), rz.1.to_degrees(), rz.2.to_degrees(), w.x, w.y, w.z);
                }
                None => line += &format!(" | {n} -"),
            }
        }
        println!("{line}");
        if std::env::var("PROBE_JOINTS").is_ok() {
            let errs: Vec<String> = btb_core::engine::physics::joints::debug_anchor_errors().into_iter()
                .filter(|(n, _)| !n.contains("HUDWall")).map(|(n, e)| format!("{n} {e:.3}")).collect();
            println!("      joints: {}", errs.join(" | "));
        }
        // Every rigidbody that moves fast (|v| > 20) or is NaN: name, speed, parent.
        if std::env::var("PROBE_FAST").is_ok() {
            for g in btb_core::engine::scene::world().objects.iter() {
                if let Some(r) = g.get_component::<btb_core::engine::physics::Rigidbody>() {
                    let p = g.transform.position();
                    let v = r.get_point_velocity(p);
                    if !(v.length() <= 20.0) {
                        let par = g.transform.parent().map(|t| t.game_object().name.clone()).unwrap_or_default();
                        println!("      fast {} (parent {par}) v {:.1} pos ({:.2},{:.2})", g.name, v.length(), p.x, p.y);
                    }
                }
            }
        }
    }
}
