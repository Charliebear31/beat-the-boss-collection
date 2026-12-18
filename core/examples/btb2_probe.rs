//! Native BTB2 probe (no window, no wasm2c): boots BTB2 like btbpc.exe and runs N frames with no input, so the
//! engine's logs (joint diag / fast diag in physics/joints.rs) show the boss's physics.
//!   cargo run --release --example btb2_probe -- <frames>
//! Env: BTB2_PAK (default ../run/data/btb2.pak), BTB_SAVE_DIR (required: the probe's own save folder, never the
//! player's C:\save).

fn main() {
    let frames: u32 = std::env::args().nth(1).and_then(|s| s.parse().ok()).unwrap_or(300);
    let save = std::env::var("BTB_SAVE_DIR").expect("set BTB_SAVE_DIR to a scratch folder");
    let _ = std::fs::create_dir_all(format!("{save}/cache"));
    if std::env::var("BTB2_PAK").is_err() {
        std::env::set_var("BTB2_PAK", concat!(env!("CARGO_MANIFEST_DIR"), "/../run/data/btb2.pak"));
    }
    std::env::set_var("JG_BOOT", "btb2");
    btb_core::jg_start(1280, 720);
    // PROBE_BREAK=<frame>: break the classroom's left speaker then (HighSchoolLeftSpeakerScript.DestroyWorkingSpeaker,
    // as after its 5th hard hit); PROBE_WATCH=<name>: print that object's pose every 5 frames.
    let brk: Option<u32> = std::env::var("PROBE_BREAK").ok().and_then(|s| s.parse().ok());
    let watch = std::env::var("PROBE_WATCH").ok();
    for f in 0..frames {
        // PROBE_PICK=<frame>,<x>,<y>,...: what PlayScene.PickGameObject returns at those screen points (y from the bottom).
        if let Ok(pk) = std::env::var("PROBE_PICK") {
            let v: Vec<f32> = pk.split(',').filter_map(|s| s.trim().parse().ok()).collect();
            if v.len() >= 3 && v[0] as u32 == f {
                use btb_core::btb2::assembly_c_sharp::play_scene::PlayScene;
                if let Some(ps) = PlayScene::instance() {
                    for xy in v[1..].chunks(2) {
                        if xy.len() < 2 { break; }
                        let g = ps.pick_game_object(btb_core::engine::Vec2::new(xy[0], xy[1]));
                        let main = ps.main_camera.clone();
                        let hit = main.and_then(|c| { let (o, d) = c.screen_point_to_ray(btb_core::engine::Vec3::new(xy[0], xy[1], 0.0));
                            btb_core::engine::physics::raycast(o, d, f32::INFINITY, !1024, btb_core::engine::physics::QueryTriggerInteraction::UseGlobal)
                                .map(|h| { let go = h.collider.base.game_object(); format!("{} layer {} at {:?} active {} col_enabled {}", go.name, go.layer, h.point, go.active_in_hierarchy(), h.collider.base.enabled) }) });
                        println!("f{f} pick ({},{}) -> {:?}; main ray hits {:?}; Key colliders {}", xy[0], xy[1], g.map(|g| g.name.clone()), hit, btb_core::engine::physics::debug_collider("Key"));
                    }
                }
            }
        }
        // PROBE_ALARM=<frame>: HighSchoolAlarmScript.ClickAction (pulling the fire alarm); then every 20 frames the
        // particle count, emission flag and playing state of every ParticleSystem under the alarm.
        if let Some(af) = std::env::var("PROBE_ALARM").ok().and_then(|s| s.parse::<u32>().ok()) {
            use btb_core::btb2::assembly_c_sharp::high_school_alarm_script::HighSchoolAlarmScript;
            use btb_core::btb2::assembly_c_sharp::stage_object_script::StageObjectScriptVirtual;
            let al = btb_core::engine::scene::world().objects.iter().filter(|o| o.active_in_hierarchy()).find_map(|o| o.get_component::<HighSchoolAlarmScript>());
            if f == af {
                for o in btb_core::engine::scene::world().objects.iter() { if let Some(a) = o.get_component::<HighSchoolAlarmScript>() {
                    println!("  alarm on '{}' active {} prefab {:?} go {:?} ps {:?}", o.name, o.active_in_hierarchy(), a.alarm_water_prefab.as_ref().map(|g| g.name.clone()), a.alarm_water_go.as_ref().map(|g| (g.name.clone(), g.get_components_in_children::<btb_core::engine::particles::ParticleSystem>(true).len())), a.alarm_water_ps.is_some());
                } }
            }
            if f == af { match &al { Some(a) => { println!("f{f} pull alarm (ps {:?})", a.alarm_water_ps.is_some()); a.clone().click_action(btb_core::engine::Vec3::ZERO, btb_core::engine::Vec3::ZERO); } None => println!("no alarm") } }
            if f >= af && (f - af) % 20 == 0 && f < af + 300 {
                if let Some(go) = al.as_ref().and_then(|a| a.alarm_water_go.clone()) {
                    let pss = go.get_components_in_children::<btb_core::engine::particles::ParticleSystem>(true);
                    let s: Vec<String> = pss.iter().map(|p| { let g = p.base.game_object(); format!("{}: n {} em {} play {} at {:?}", g.name, p.particles().len(), p.emission.enabled, p.is_playing(), g.transform.position()) }).collect();
                    println!("f{f} alarm water: {}", s.join(" | "));
                    if f == af + 100 {
                        for p in &pss {
                            let ps = p.particles();
                            for q in ps.iter().take(3) { println!("    {} pos {:?} vel {:?} size {:?} col {:?} life {:.2}/{:.2}", p.base.game_object().name, q.position, q.velocity, q.start_size3d, q.start_color, q.remaining_lifetime, q.start_lifetime); }
                        }
                    }
                }
            }
        }
        // PROBE_FIND="<every>;sub|sub": every <every> frames, the active objects whose name contains each sub.
        if let Ok(spec) = std::env::var("PROBE_FIND") {
            if let Some((ev, subs)) = spec.split_once(';') {
                let ev: u32 = ev.parse().unwrap_or(60);
                if f % ev == 0 {
                    for sub in subs.split('|') {
                        let hits: Vec<String> = btb_core::engine::scene::world().objects.iter()
                            .filter(|o| o.active_in_hierarchy() && o.name.contains(sub))
                            .map(|o| format!("{}@{:.1},{:.1},{:.1}", o.name, o.transform.position().x, o.transform.position().y, o.transform.position().z)).take(8).collect();
                        println!("f{f} find '{sub}': {}", if hits.is_empty() { "-".to_string() } else { hits.join(" ") });
                    }
                }
            }
        }
        // PROBE_HIDE="<frame>;name": deactivate the objects called name then (e.g. a menu's BackgroundCloseButton
        // that takes the probe's taps).
        if let Some((fr, name)) = std::env::var("PROBE_HIDE").ok().as_deref().and_then(|s| s.split_once(';')).map(|(a, b)| (a.to_string(), b.to_string())) {
            if fr.parse::<u32>().ok() == Some(f) {
                let gos: Vec<_> = btb_core::engine::scene::world().objects.iter().filter(|o| o.name == name).cloned().collect();
                for g in gos { btb_core::engine::scene::set_active(&g, false); println!("f{f} hid '{name}'"); }
            }
        }
        // PROBE_TREE=<frame>: ChristmasTreeWeaponManagerScript.CreateWeapon at x 0 (as a tap there, past any menu).
        if std::env::var("PROBE_TREE").ok().and_then(|s| s.parse::<u32>().ok()) == Some(f) {
            use btb_core::btb2::assembly_c_sharp::christmas_tree_weapon_manager_script::ChristmasTreeWeaponManagerScript;
            use btb_core::btb2::assembly_c_sharp::weapon_manager::WeaponManagerVirtual;
            let m = btb_core::engine::scene::world().objects.iter().find_map(|o| o.get_component::<ChristmasTreeWeaponManagerScript>());
            match m {
                Some(m) => { let w = m.create_weapon(None, glam::Vec3::ZERO, glam::Vec3::ZERO, 0.0, btb_core::btb2::assembly_c_sharp::touch_type::TouchType::OnEnded); println!("f{f} tree created: {}", w.is_some()); }
                None => println!("f{f} no tree manager"),
            }
        }
        // PROBE_BALL=<frame>: FootBallWeaponManager.CreateWeapon at the screen centre.
        if std::env::var("PROBE_BALL").ok().and_then(|s| s.parse::<u32>().ok()) == Some(f) {
            use btb_core::btb2::assembly_c_sharp::foot_ball_weapon_manager::FootBallWeaponManager;
            use btb_core::btb2::assembly_c_sharp::weapon_manager::WeaponManagerVirtual;
            let m = btb_core::engine::scene::world().objects.iter().find_map(|o| o.get_component::<FootBallWeaponManager>());
            match m {
                Some(m) => { let w = m.create_weapon(None, glam::Vec3::new(0.0, 0.0, 0.0), glam::Vec3::new(0.3, 0.2, 0.0), 1.0, btb_core::btb2::assembly_c_sharp::touch_type::TouchType::OnEnded); println!("f{f} ball created: {}", w.is_some()); }
                None => println!("f{f} no ball manager"),
            }
        }
        // PROBE_TURRET=<frame>: SpinningTurretWeaponManager.CreateWeapon at the centre, then held "dragged" (the
        // DraggableObject flag) for 4 s; prints the spinner's angular velocity, inertia and shots every 15 frames.
        if let Ok(fr) = std::env::var("PROBE_TURRET").map(|s| s.parse::<u32>().unwrap_or(u32::MAX)) {
            use btb_core::btb2::assembly_c_sharp::spinning_turret_weapon_manager::SpinningTurretWeaponManager;
            use btb_core::btb2::assembly_c_sharp::spinning_turret_weapon_script::SpinningTurretWeaponScript;
            use btb_core::btb2::assembly_c_sharp::weapon_manager::WeaponManagerVirtual;
            if f + 20 == fr {
                // The manager only exists once the weapon is selected (WeaponManagerHandler.SelectWeapon).
                use btb_core::btb2::assembly_c_sharp::weapon_manager_handler::WeaponManagerHandler;
                match btb_core::engine::scene::world().objects.iter().find_map(|o| o.get_component::<WeaponManagerHandler>()) {
                    Some(h) => h.select_weapon(btb_core::btb2::assembly_c_sharp::weapon_id::WeaponID::SpinningTurret),
                    None => println!("f{f} no WeaponManagerHandler"),
                }
            }
            if f == fr {
                let m = btb_core::engine::scene::world().objects.iter().find_map(|o| o.get_component::<SpinningTurretWeaponManager>());
                match m {
                    Some(m) => { let w = m.create_weapon(None, glam::Vec3::ZERO, glam::Vec3::new(0.0, 0.5, 0.0), 1.0, btb_core::btb2::assembly_c_sharp::touch_type::TouchType::OnEnded); println!("f{f} turret created: {}", w.is_some()); }
                    None => println!("f{f} no turret manager"),
                }
            }
            // PROBE_TURRET_TOUCH: a real press held on the turret from fr+40 to fr+280 (raw touch input), with the
            // scratch save's menu buttons switched off first so PickGameObject reaches the turret.
            if std::env::var("PROBE_TURRET_TOUCH").is_ok() {
                if f + 25 == fr {
                    for o in btb_core::engine::scene::world().objects.iter().filter(|o| o.name == "BackgroundCloseButton" || o.name == "BackgroundDoNotClose") { btb_core::engine::scene::set_active(o, false); }
                }
                let raw = unsafe { &mut *btb_core::jg_input_ptr() };
                if f >= fr + 40 && f < fr + 280 {
                    let tur = btb_core::engine::scene::world().objects.iter().find(|o| o.name.contains("Clone") && o.get_component::<SpinningTurretWeaponScript>().is_some()).cloned();
                    if let (Some(cam), Some(t)) = (btb_core::engine::render::Camera::main(), tur) {
                        let sp = cam.world_to_screen_point(t.transform.position());
                        raw.touch = 1; raw.tx = sp.x * 854.0 / 1280.0; raw.ty = (720.0 - sp.y) * 480.0 / 720.0;
                    }
                }
                if f == fr + 280 { raw.touch = 0; }
                if f > fr && (f - fr) % 15 == 0 {
                    let n = btb_core::engine::scene::world().objects.iter().filter(|o| o.active_in_hierarchy() && o.name.contains("SpinningTurret")).count();
                    println!("f{f} touch {} objects named SpinningTurret*: {n}", raw.touch);
                }
            }
            if f > fr && f < fr + 400 {
                for o in btb_core::engine::scene::world().objects.iter() {
                    let Some(t) = o.get_component::<SpinningTurretWeaponScript>() else { continue };
                    if std::env::var("PROBE_TURRET_HOLD").is_ok() { if let Some(d) = t.dragger.clone() { d.m().is_being_dragged = f < fr + 240; } }
                    // What a press on the turret picks (PlayScene.PickGameObject) and whether it counts as draggable.
                    if f == fr + 30 && o.name.contains("Clone") {
                        use btb_core::btb2::assembly_c_sharp::play_scene::PlayScene;
                        if let Some(ps) = PlayScene::instance() {
                            if let Some(cam) = ps.main_camera.clone() {
                                let sp = cam.world_to_screen_point(o.transform.position());
                                let g = ps.pick_game_object(btb_core::engine::Vec2::new(sp.x, sp.y));
                                let (ro, rd) = cam.screen_point_to_ray(btb_core::engine::Vec3::new(sp.x, sp.y, 0.0));
                                let hit = btb_core::engine::physics::raycast(ro, rd, f32::INFINITY, !1024, btb_core::engine::physics::QueryTriggerInteraction::UseGlobal)
                                    .map(|h| { let go = h.collider.base.game_object(); format!("{} layer {} at {:?}", go.name, go.layer, h.point) });
                                let cols: Vec<String> = o.get_components_in_children::<btb_core::engine::physics::Collider>(true).iter().map(|c| { let g = c.base.game_object(); format!("{} layer {} trig {} en {}", g.name, g.layer, c.is_trigger, c.base.enabled) }).collect();
                                println!("f{f} turret screen {:?} layer {} pick -> {:?}; ray hits {:?}; colliders {:?}; draggable {:?}", sp, o.layer, g.as_ref().map(|g| g.name.clone()), hit, cols, t.dragger.as_ref().map(|d| d.is_draggable));
                            }
                        }
                    }
                    if (f - fr) % 15 == 0 {
                        let sp = t.spinner.clone();
                        let rb = sp.as_ref().and_then(|s| s.get_component::<btb_core::engine::physics::Rigidbody>());
                        println!("f{f} turret '{}' pos {:?} dragged {:?} spinner {} angvel {:?} maxang {:?} kin {:?} cons {:?} cd {:.2}",
                            o.name, o.transform.position(), t.dragger.as_ref().map(|d| d.is_being_dragged), sp.is_some(),
                            rb.as_ref().map(|r| r.angular_velocity), rb.as_ref().map(|r| r.max_angular_velocity),
                            rb.as_ref().map(|r| r.is_kinematic), rb.as_ref().map(|r| r.constraints), t.shot_cool_down_timer);
                    }
                }
            }
        }
        // PROBE_MAT="<frame>;sub": at <frame>, every MeshRenderer on objects whose name contains sub: its materials,
        // shader id and textures.
        if let Ok(spec) = std::env::var("PROBE_MAT") {
            if let Some((fr, sub)) = spec.split_once(';') {
                let (fr, every) = fr.split_once('+').map(|(a, b)| (a, b.parse::<u32>().unwrap_or(0))).unwrap_or((fr, 0));
                let fr0 = fr.parse::<u32>().unwrap_or(u32::MAX);
                if f == fr0 || (every > 0 && f > fr0 && (f - fr0) % every == 0) {
                    for o in btb_core::engine::scene::world().objects.iter().filter(|o| o.active_in_hierarchy() && o.name.contains(sub)).take(6) {
                        let t = &o.transform;
                        let mb = o.get_component::<btb_core::engine::render::MeshRenderer>().and_then(|mr| mr.mesh.clone())
                            .map(|m| { let (mut lo, mut hi) = (glam::Vec3::splat(f32::MAX), glam::Vec3::splat(f32::MIN)); for v in &m.vertices { lo = lo.min(*v); hi = hi.max(*v); } (lo, hi) });
                        println!("f{f} xf '{}': pos {:?} rot {:?} lossy {:?} mesh {:?}", o.name, t.position(), t.rotation().to_euler(glam::EulerRot::XYZ), t.lossy_scale(), mb);
                        if let Some(sp) = o.get_component::<btb_core::btb2::assembly_c_sharp::tk2d_sprite::tk2dSprite>() {
                            #[allow(unused_imports)]
                            use btb_core::btb2::assembly_c_sharp::{tk2d_sprite::tk2dSpriteVirtual, tk2d_base_sprite::tk2dBaseSpriteVirtual};
                            let s = sp.tk2d_sprite();
                            println!("      tk2d id {} verts {:?} mesh verts {:?}", sp.tk2d_base_sprite()._sprite_id, s.mesh_vertices, s.mesh.as_ref().map(|m| m.vertices.clone()));
                        }
                    }
                }
                if fr0 == f {
                    for o in btb_core::engine::scene::world().objects.iter().filter(|o| o.active_in_hierarchy() && o.name.contains(sub)).take(6) {
                        if let Some(mr) = o.get_component::<btb_core::engine::render::MeshRenderer>() {
                            for m in &mr.materials {
                                let tex: Vec<String> = m.textures.iter().map(|t| t.as_ref().map(|t| format!("{} {}x{}", t.name, t.width, t.height)).unwrap_or("-".into())).collect();
                                println!("f{f} mat '{}' on '{}': '{}' shader {} tex {:?} p0 {:?}", sub, o.name, m.name, m.shader, tex, m.params[0]);
                                if let Some(me) = &mr.mesh {
                                    let uv: Vec<_> = me.uv.iter().step_by((me.uv.len() / 6).max(1)).collect();
                                    println!("      mesh '{}' {} verts {} uv {} normals, uv sample {:?}", me.name, me.vertices.len(), me.uv.len(), me.normals.len(), uv);
                                }
                            }
                        } else { println!("f{f} mat '{}' on '{}': no MeshRenderer", sub, o.name); }
                    }
                }
            }
        }
        // PROBE_FN=<frame>: the Fruit Ninja ("ultra slash") kill: at <frame> the boss gets canFruitNinjaKill (as after
        // 8 kills) and HP just above DEAD_HP, so UpdateBossState starts DoFruitNinjaKill; from <frame>+40 a held
        // touch swipes back and forth over the boss body; state printed every 20 frames for 400 frames.
        if let Some(ff) = std::env::var("PROBE_FN").ok().and_then(|s| s.parse::<u32>().ok()) {
            use btb_core::btb2::assembly_c_sharp::play_scene::PlayScene;
            if let Some(p) = PlayScene::instance() {
                if let Some(b) = p.get_current_boss() {
                    if f == ff {
                        let s = b.m().boss_script_mut();
                        s.can_fruit_ninja_kill = true;
                        s.fruit_ninja_kill_count = 8;
                        s.bk_current_hp = s.dead_hp + 10.0;
                        println!("f{f} FN armed: hp {} dead {}", s.bk_current_hp, s.dead_hp);
                    }
                    let raw = unsafe { &mut *btb_core::jg_input_ptr() };
                    if f >= ff + 40 && f < ff + 300 {
                        if let (Some(cam), Some(h)) = (btb_core::engine::render::Camera::main(), btb_core::engine::scene::find("body")) {
                            let sp = cam.world_to_screen_point(h.transform.position());
                            let k = ((f - ff - 40) % 30) as f32 / 30.0;
                            let dx = if ((f - ff - 40) / 30) % 2 == 0 { -200.0 + 400.0 * k } else { 200.0 - 400.0 * k };
                            raw.touch = 1; raw.tx = (sp.x + dx) * 854.0 / 1280.0; raw.ty = (720.0 - sp.y) * 480.0 / 720.0;
                        }
                    } else if f == ff + 300 { raw.touch = 0; }
                    if f >= ff && (f - ff) % 20 == 0 && f < ff + 400 {
                        let s = b.boss_script();
                        let combo = p.combo_controller().map(|c| c.get_combo_count()).unwrap_or(-1);
                        println!("f{f} FN: is_fn {} can {} hp {:.0} state {:?} weapon {:?} combo {} timescale {:.2}", s.bk_is_fruit_ninja_kill,
                            s.can_fruit_ninja_kill, s.bk_current_hp, s.bk_boss_state, p.get_current_weapon_id(), combo, btb_core::engine::time::time_scale());
                    }
                }
            }
        }
        // PROBE_FIRE="<select frame>,<weapon id>,<first tap>,<taps>,<period>": PlayScene.SelectWeapon, then 2-frame
        // touches on the boss's head; head/body position and the body's isKinematic every 5 frames for 300 frames.
        if let Ok(spec) = std::env::var("PROBE_FIRE") {
            let v: Vec<u32> = spec.split(',').filter_map(|s| s.trim().parse().ok()).collect();
            if v.len() == 5 {
                use btb_core::btb2::assembly_c_sharp::play_scene::PlayScene;
                use btb_core::btb2::assembly_c_sharp::weapon_id::WeaponID;
                if f == v[0] { match PlayScene::instance() { Some(p) => { println!("f{f} select weapon {}", v[1]); p.select_weapon(WeaponID::from_i32(v[1] as i32)); } None => println!("no PlayScene") } }
                let raw = unsafe { &mut *btb_core::jg_input_ptr() };
                for k in 0..v[3] {
                    let fr = v[2] + k * v[4];
                    if f == fr {
                        if let (Some(cam), Some(h)) = (btb_core::engine::render::Camera::main(), btb_core::engine::scene::find("head")) {
                            let sp = cam.world_to_screen_point(h.transform.position());
                            raw.touch = 1; raw.tx = sp.x * 854.0 / 1280.0; raw.ty = (720.0 - sp.y) * 480.0 / 720.0;
                            println!("      fire f{f} at gamepad ({:.0}, {:.0})", raw.tx, raw.ty);
                            if let Some(ps) = PlayScene::instance() {
                                let picked = ps.pick_game_object(glam::Vec2::new(sp.x, sp.y));
                                println!("      pick at head: {:?}", picked.map(|g| (g.name.clone(), g.layer, g.transform.position().z)));
                            }
                        }
                    }
                    let hold: u32 = std::env::var("PROBE_FIREHOLD").ok().and_then(|s| s.parse().ok()).unwrap_or(2);
                    if f > fr && f < fr + hold && std::env::var("PROBE_FIRESTILL").is_err() {
                        if let (Some(cam), Some(h)) = (btb_core::engine::render::Camera::main(), btb_core::engine::scene::find("head")) {
                            let sp = cam.world_to_screen_point(h.transform.position());
                            raw.tx = sp.x * 854.0 / 1280.0; raw.ty = (720.0 - sp.y) * 480.0 / 720.0;
                        }
                    }
                    if f == fr + hold { raw.touch = 0; }
                }
                if f >= v[2] && f < v[2] + 300 && (f - v[2]) % 5 == 0 {
                    if let (Some(h), Some(b)) = (btb_core::engine::scene::find("head"), btb_core::engine::scene::find("body")) {
                        let rb = b.get_component::<btb_core::engine::physics::Rigidbody>();
                        println!("f{f} body ({:.3},{:.3}) head ({:.3},{:.3}) kin {:?} v {:?} ts {:.2} fdt {:.4}", b.transform.position().x, b.transform.position().y, h.transform.position().x, h.transform.position().y,
                            rb.as_ref().map(|r| r.is_kinematic), rb.as_ref().map(|r| (r.velocity.x * 100.0).round() / 100.0), btb_core::engine::time::time_scale(), btb_core::engine::time::fixed_delta_time());
                    }
                }
            }
        }
        // PROBE_GUNS=<frame>: load every Weapons/<id>WeaponManagerPrefab and print each gun's ammoCount / pumpTime.
        if std::env::var("PROBE_GUNS").ok().and_then(|s| s.parse::<u32>().ok()) == Some(f) {
            use btb_core::btb2::assembly_c_sharp::weapon_manager_handler::WeaponManagerHandler;
            use btb_core::btb2::assembly_c_sharp::weapon_id::WeaponID;
            use btb_core::btb2::assembly_c_sharp::gun_weapon_manager::GunWeaponManager;
            let mut n = 0;
            for i in 0..400 {
                let id = WeaponID::from_i32(i);
                if i > 0 && id == WeaponID::None { continue; }
                let Some(pf) = WeaponManagerHandler::get_weapon_manager_prefab(id) else { continue };
                n += 1;
                for slot in pf.comps.iter() {
                    if let Some(g) = GunWeaponManager::dyn_from_slot(slot) {
                        let gm = g.gun_weapon_manager();
                        println!("gun {:?}: ammoCount {:?} pumpTime {:?}", id, gm.ammo_count, gm.pump_time);
                    }
                }
            }
            println!("weapon prefabs loaded: {n}");
        }        // PROBE_CAN=<frame>: put the boss's head in the classroom trash can (HighSchoolCanScript.AttachBossToCan),
        // break the can's joint 80 frames later (as when he is pulled out) and print head vs body every 10 frames.
        if let Some(cf) = std::env::var("PROBE_CAN").ok().and_then(|s| s.parse::<u32>().ok()) {
            use btb_core::btb2::assembly_c_sharp::high_school_can_script::HighSchoolCanScript;
            let can = btb_core::engine::scene::find("Can").and_then(|g| g.get_component::<HighSchoolCanScript>());
            if f == cf { if let Some(c) = &can { println!("f{f} head into can"); c.attach_boss_to_can(); } else { println!("no Can"); } }
            if f == cf + 80 { if let Some(c) = &can { if let Some(j) = c.can_boss_joint.clone() { println!("f{f} break can joint"); j.m().break_force = 0.0; } } }
            if f >= cf && (f - cf) % 10 == 0 {
                let h = btb_core::engine::scene::find("head"); let b = btb_core::engine::scene::find("body");
                if let (Some(h), Some(b)) = (h, b) {
                    let (hp, bp) = (h.transform.position(), b.transform.position());
                    let (ax, ay, az) = h.transform.rotation().to_euler(glam::EulerRot::XYZ);
                    println!("f{f} head-body ({:.2},{:.2},{:.2}) head scale {:.2} rotz {:.0}", hp.x - bp.x, hp.y - bp.y, hp.z - bp.z, h.transform.local_scale.x, az.to_degrees() + 0.0 * (ax + ay));
                }
            }
        }        // PROBE_JITTER=<from frame>: average per-frame movement of head and body from then on (printed at the end).
        if let Some(jf) = std::env::var("PROBE_JITTER").ok().and_then(|s| s.parse::<u32>().ok()) {
            thread_local! { static J: std::cell::RefCell<(Option<(btb_core::engine::Vec3, btb_core::engine::Vec3)>, f32, f32, f32, f32, u32)> = std::cell::RefCell::new((None, 0.0, 0.0, 0.0, 0.0, 0)); }
            if f >= jf {
                if let (Some(h), Some(b)) = (btb_core::engine::scene::find("head"), btb_core::engine::scene::find("body")) {
                    let (hp, bp) = (h.transform.position(), b.transform.position());
                    if std::env::var("PROBE_JITTERLOG").is_ok() && f < jf + 90 { println!("JPOS f{f} head ({:.4},{:.4}) rot {:.2} body ({:.4},{:.4}) rot {:.2}", hp.x, hp.y, (2.0*h.transform.rotation().z.atan2(h.transform.rotation().w)).to_degrees(), bp.x, bp.y, (2.0*b.transform.rotation().z.atan2(b.transform.rotation().w)).to_degrees()); }
                    J.with(|j| { let mut j = j.borrow_mut();
                        if let Some((ph, pb)) = j.0 { let (dh, db) = ((hp - ph).length(), (bp - pb).length()); j.1 += dh; j.2 += db; j.3 = j.3.max(dh); j.4 = j.4.max(db); j.5 += 1; }
                        j.0 = Some((hp, bp)); });
                }
            }
            if f + 1 == frames { J.with(|j| { let j = j.borrow(); let n = j.5.max(1) as f32;
                println!("JITTER frames {} head avg {:.4} max {:.4} body avg {:.4} max {:.4} (m/frame)", j.5, j.1 / n, j.3, j.2 / n, j.4); }); }
        }        // PROBE_BUY=<frame>,<bank item id>: HUD.SelectBankItem (the bank button); coins/diamonds printed before and 120 frames after.
        if let Ok(b) = std::env::var("PROBE_BUY") {
            let v: Vec<i32> = b.split(',').filter_map(|s| s.trim().parse().ok()).collect();
            if v.len() == 2 {
                let money = || btb_core::btb2::assembly_c_sharp::game_model::GameModel::instance().and_then(|g| g.player_info()).map(|p| (p.coins(), p.diamonds()));
                if f as i32 == v[0] {
                    println!("f{f} BUY item {} money before {:?}", v[1], money());
                    let hud = btb_core::engine::scene::world().objects.iter().find_map(|o| o.get_component::<btb_core::btb2::assembly_c_sharp::hud::HUD>());
                    match hud { Some(h) => h.select_bank_item(btb_core::btb2::assembly_c_sharp::bank_item_id::BankItemID::from_i32(v[1])), None => println!("no HUD") }
                }
                if f as i32 == v[0] + 120 { println!("f{f} BUY money after {:?}", money()); }
            }
        }        // PROBE_MENU=<frame>: HUD.OpenMenu; then prints 5HitBossBox, 7HitBossBoxJoint and the boss body x every 3 frames for 60 frames.
        if let Some(mf) = std::env::var("PROBE_MENU").ok().and_then(|s| s.parse::<u32>().ok()) {
            if f == mf {
                let hud = btb_core::engine::scene::world().objects.iter().find_map(|o| o.get_component::<btb_core::btb2::assembly_c_sharp::hud::HUD>());
                match hud { Some(h) => { h.open_menu(); println!("f{f} MENU open"); } None => println!("no HUD") }
            }
            if f >= mf && f <= mf + 60 && (f - mf) % 3 == 0 {
                let px = |n: &str| btb_core::engine::scene::find(n).map(|g| { let p = g.transform.position(); format!("({:.2},{:.2})", p.x, p.y) }).unwrap_or("-".into());
                println!("f{f} MENU box {} joint {} body {} head {}", px("5HitBossBox"), px("7HitBossBoxJoint"), px("body"), px("head"));
            }
        }        // PROBE_MOVE=<frame>,dx,dy: moves every rigidbody of the boss (the parent of "body") by (dx,dy).
        if let Ok(mv) = std::env::var("PROBE_MOVE") {
            let v: Vec<f32> = mv.split(',').filter_map(|s| s.parse().ok()).collect();
            if v.len() == 3 && v[0] as u32 == f {
                if let Some(root) = btb_core::engine::scene::find("body").and_then(|b| b.transform.parent()) {
                    for rb in root.game_object().get_components_in_children::<btb_core::engine::physics::Rigidbody>(true) {
                        let p = rb.position() + btb_core::engine::Vec3::new(v[1], v[2], 0.0);
                        rb.game_object().transform.set_position(p);
                        rb.m().velocity = btb_core::engine::Vec3::ZERO;
                    }
                    println!("f{f} moved boss by ({}, {})", v[1], v[2]);
                }
            }
        }        // PROBE_TRACE=<from>,<to>: body/head position, velocity every frame.
        if let Ok(tr) = std::env::var("PROBE_TRACE") {
            let v: Vec<u32> = tr.split(',').filter_map(|s| s.parse().ok()).collect();
            if v.len() == 2 && f >= v[0] && f <= v[1] {
                for n in ["body", "head", "leftFoot", "rightHand"] {
                    if let Some(g) = btb_core::engine::scene::find(n) {
                        let p = g.transform.position();
                        let rb = g.get_component::<btb_core::engine::physics::Rigidbody>();
                        let (vel, w) = rb.map(|r| (r.velocity, r.angular_velocity.z)).unwrap_or_default();
                        print!("{n} ({:.4},{:.4}) v({:.2},{:.2}) w {:.2} | ", p.x, p.y, vel.x, vel.y, w);
                    }
                }
                println!(" f{f}");
            }
        }        if brk == Some(f) {
            use btb_core::btb2::assembly_c_sharp::high_school_left_speaker_script::HighSchoolLeftSpeakerScript;
            use btb_core::btb2::assembly_c_sharp::high_school_speaker_script::HighSchoolSpeakerScriptVirtual;
            match btb_core::engine::scene::find("LeftSpeaker").and_then(|g| g.get_component::<HighSchoolLeftSpeakerScript>()) {
                Some(s) => { println!("f{f} breaking LeftSpeaker"); s.destroy_working_speaker(); }
                None => println!("f{f} no LeftSpeaker"),
            }
        }
        // PROBE_KICK=<frame>,<vx>: set the watched object's Rigidbody.velocity to (vx, 0, 0) then (a hit).
        if let (Ok(k), Some(w)) = (std::env::var("PROBE_KICK"), &watch) {
            let v: Vec<f32> = k.split(',').filter_map(|s| s.parse().ok()).collect();
            if v.len() == 2 && v[0] as u32 == f {
                if let Some(r) = btb_core::engine::scene::find(w).and_then(|g| g.get_component::<btb_core::engine::physics::Rigidbody>()) {
                    r.m().velocity = btb_core::engine::Vec3::new(v[1], 0.0, 0.0);
                    println!("f{f} kick {w} vx {}", v[1]);
                }
            }
        }
        if let (Some(w), true) = (&watch, f % std::env::var("PROBE_EVERY").ok().and_then(|s| s.parse::<u32>().ok()).unwrap_or(5) == 0) {
            if let Some(g) = btb_core::engine::scene::find(w) {
                let p = g.transform.position();
                let (ax, ang) = g.transform.rotation().to_axis_angle();
                println!("f{f} {w} at ({:.3},{:.3}) rot {:.1} deg", p.x, p.y, ang.to_degrees() * ax.z.signum());
                println!("      {}", btb_core::engine::physics::debug_body(w));
                if let Ok(w2) = std::env::var("PROBE_WATCH2") { println!("      {} {}", w2, btb_core::engine::physics::debug_body(&w2)); }
            }
        }
        btb_core::jg_tick(1.0 / 60.0);
        if f % 60 == 0 {
            for n in ["head", "body"] {
                if let Some(g) = btb_core::engine::scene::find(n) {
                    let p = g.transform.position();
                    println!("f{f} {n} at ({:.2},{:.2},{:.3})", p.x, p.y, p.z);
                }
            }
        }
    }
}
