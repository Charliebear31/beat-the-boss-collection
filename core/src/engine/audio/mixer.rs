//! UnityEngine.Audio.AudioMixer, read from the exported .mixer YAML (AudioMixerController + groups, effects
//! and snapshots). Groups have a volume (dB) and pitch, and an effect chain; the effects run here are
//! Attenuation (the group volume), Echo, SFX Reverb and Lowpass/Highpass Simple. Exposed parameters back
//! SetFloat/GetFloat/ClearFloat; snapshots back FindSnapshot/TransitionTo.
//!
//! The game ships one mixer ("Dream Eater": Master with Echo 500 ms / wet 0.59 and an SFX Reverb whose
//! room level is -10000 mB, i.e. silent) used by Monster_Incubus through outputAudioMixerGroup.

use super::dsp::{db_to_gain, Echo, LowPass, Reverb, ReverbParams};
use crate::engine::gc::Gc;
use std::collections::HashMap;

pub struct AudioMixer {
    pub name: String,
    pub groups: Vec<GroupData>,
    pub snapshots: Vec<Snapshot>,
    /// Exposed parameter name -> guid.
    pub exposed: Vec<(String, String)>,
    /// Current value of every parameter guid (snapshot blend + SetFloat overrides).
    values: HashMap<String, f32>,
    overrides: HashMap<String, f32>,
    /// Snapshot transition: from values, target snapshot, time left / total.
    transition: Option<(HashMap<String, f32>, usize, f32, f32)>,
    current_snapshot: usize,
}

pub struct GroupData {
    pub name: String,
    pub parent: Option<usize>,
    pub children: Vec<usize>,
    pub volume_guid: String,
    pub pitch_guid: String,
    pub effects: Vec<EffectData>,
    pub mute: bool,
    pub bypass_effects: bool,
    // runtime
    pub(crate) bus: Vec<f32>,
    pub(crate) used: bool,
    pub(crate) echo: Vec<Echo>,
    pub(crate) reverb: Vec<Box<Reverb>>,
    pub(crate) lowpass: Vec<LowPass>,
    pub(crate) scratch: Vec<f32>,
}

pub struct EffectData {
    pub name: String,
    pub bypass: bool,
    /// Param_N guids in order.
    pub params: Vec<String>,
}

pub struct Snapshot {
    pub name: String,
    pub values: HashMap<String, f32>,
}

/// UnityEngine.Audio.AudioMixerGroup: a reference to one group of a mixer.
pub struct AudioMixerGroup {
    pub name: String,
    pub audio_mixer: Gc<AudioMixer>,
    pub index: usize,
}

/// UnityEngine.Audio.AudioMixerSnapshot.
pub struct AudioMixerSnapshot {
    pub name: String,
    pub audio_mixer: Gc<AudioMixer>,
    pub index: usize,
}

struct Doc {
    id: i64,
    ty: String,
    lines: Vec<String>,
}

fn docs(text: &str) -> Vec<Doc> {
    let mut out: Vec<Doc> = Vec::new();
    for line in text.lines() {
        if let Some(rest) = line.strip_prefix("--- !u!") {
            let id = rest.split('&').nth(1).and_then(|s| s.split_whitespace().next()).and_then(|s| s.parse().ok()).unwrap_or(0);
            out.push(Doc { id, ty: String::new(), lines: Vec::new() });
        } else if let Some(d) = out.last_mut() {
            if d.ty.is_empty() && !line.starts_with(' ') {
                d.ty = line.trim_end_matches(':').trim().to_string();
            } else {
                d.lines.push(line.to_string());
            }
        }
    }
    out
}

impl Doc {
    fn field(&self, key: &str) -> Option<&str> {
        let pre = format!("  {key}:");
        self.lines.iter().find_map(|l| l.strip_prefix(&pre).map(|v| v.trim()))
    }
    /// The block of lines under `  key:` (more indented, or "  - " list items).
    fn block(&self, key: &str) -> Vec<&str> {
        let pre = format!("  {key}:");
        let mut out = Vec::new();
        let mut on = false;
        for l in &self.lines {
            if on {
                if l.starts_with("   ") || l.starts_with("  - ") { out.push(l.as_str()); continue; }
                break;
            }
            if l.trim_end() == pre { on = true; }
        }
        out
    }
    fn file_ids(&self, key: &str) -> Vec<i64> {
        self.block(key).iter().filter_map(|l| file_id(l)).collect()
    }
}

fn file_id(s: &str) -> Option<i64> {
    let i = s.find("fileID:")?;
    s[i + 7..].trim().trim_end_matches('}').split(|c: char| c == ',' || c == '}').next()?.trim().parse().ok()
}

impl AudioMixer {
    /// Parse an exported `.mixer` file.
    pub fn from_yaml(text: &str) -> Result<Gc<AudioMixer>, String> {
        let docs = docs(text);
        let by_id: HashMap<i64, &Doc> = docs.iter().map(|d| (d.id, d)).collect();
        let ctl = docs.iter().find(|d| d.ty == "AudioMixerController").ok_or("no AudioMixerController")?;
        let name = ctl.field("m_Name").unwrap_or("").to_string();
        let master = ctl.field("m_MasterGroup").and_then(file_id).ok_or("no m_MasterGroup")?;
        let mut groups: Vec<GroupData> = Vec::new();
        let mut ids: Vec<i64> = Vec::new();
        // Depth first from the master group.
        fn add(id: i64, parent: Option<usize>, by_id: &HashMap<i64, &Doc>, groups: &mut Vec<GroupData>, ids: &mut Vec<i64>) {
            let Some(d) = by_id.get(&id) else { return };
            let idx = groups.len();
            let effects = d
                .file_ids("m_Effects")
                .iter()
                .filter_map(|e| by_id.get(e))
                .map(|e| EffectData {
                    name: e.field("m_EffectName").unwrap_or("").to_string(),
                    bypass: e.field("m_Bypass") == Some("1"),
                    params: e.lines.iter().filter_map(|l| l.trim().strip_prefix("m_GUID:").map(|g| g.trim().to_string())).collect(),
                })
                .collect();
            groups.push(GroupData {
                name: d.field("m_Name").unwrap_or("").to_string(),
                parent,
                children: Vec::new(),
                volume_guid: d.field("m_Volume").unwrap_or("").to_string(),
                pitch_guid: d.field("m_Pitch").unwrap_or("").to_string(),
                effects,
                mute: d.field("m_Mute") == Some("1"),
                bypass_effects: d.field("m_BypassEffects") == Some("1"),
                bus: Vec::new(),
                used: false,
                echo: Vec::new(),
                reverb: Vec::new(),
                lowpass: Vec::new(),
                scratch: Vec::new(),
            });
            ids.push(id);
            if let Some(p) = parent { groups[p].children.push(idx); }
            for c in d.file_ids("m_Children") { add(c, Some(idx), by_id, groups, ids); }
        }
        add(master, None, &by_id, &mut groups, &mut ids);
        let snap_ids = ctl.file_ids("m_Snapshots");
        let mut snapshots = Vec::new();
        for sid in &snap_ids {
            let Some(d) = by_id.get(sid) else { continue };
            let mut values = HashMap::new();
            for l in d.block("m_FloatValues") {
                if let Some((k, v)) = l.trim().split_once(':') {
                    if let Ok(v) = v.trim().parse::<f32>() { values.insert(k.trim().to_string(), v); }
                }
            }
            snapshots.push(Snapshot { name: d.field("m_Name").unwrap_or("").to_string(), values });
        }
        let start = ctl.field("m_StartSnapshot").and_then(file_id).and_then(|s| snap_ids.iter().position(|x| *x == s)).unwrap_or(0);
        // m_ExposedParameters: "- guid: G" / "  name: N" pairs.
        let mut exposed = Vec::new();
        let mut guid = None;
        for l in ctl.block("m_ExposedParameters") {
            let t = l.trim().trim_start_matches("- ");
            if let Some(g) = t.strip_prefix("guid:") { guid = Some(g.trim().to_string()); }
            if let Some(n) = t.strip_prefix("name:") {
                if let Some(g) = guid.take() { exposed.push((n.trim().to_string(), g)); }
            }
        }
        let values = snapshots.get(start).map(|s| s.values.clone()).unwrap_or_default();
        let m = Gc::new(AudioMixer {
            name,
            groups,
            snapshots,
            exposed,
            values,
            overrides: HashMap::new(),
            transition: None,
            current_snapshot: start,
        });
        super::register_mixer(&m);
        Ok(m)
    }

    fn value(&self, guid: &str, default: f32) -> f32 {
        if let Some(v) = self.overrides.get(guid) { return *v; }
        self.values.get(guid).copied().unwrap_or(default)
    }

    pub(crate) fn group_gain(&self, g: usize) -> f32 {
        let gd = &self.groups[g];
        if gd.mute { return 0.0; }
        db_to_gain(self.value(&gd.volume_guid, 0.0))
    }

    /// Pitch of a group including its parents (multiplies voice playback rate).
    pub(crate) fn group_pitch(&self, mut g: usize) -> f32 {
        let mut p = 1.0;
        loop {
            p *= self.value(&self.groups[g].pitch_guid, 1.0);
            match self.groups[g].parent { Some(x) => g = x, None => return p }
        }
    }

    /// Advance snapshot transitions (called once per frame).
    pub(crate) fn update(&mut self, dt: f32) {
        if let Some((from, to, left, total)) = &mut self.transition {
            *left -= dt;
            let t = if *total <= 0.0 { 1.0 } else { (1.0 - *left / *total).clamp(0.0, 1.0) };
            let target = &self.snapshots[*to].values;
            let mut v = HashMap::new();
            for (k, b) in target {
                let a = from.get(k).copied().unwrap_or(*b);
                v.insert(k.clone(), a + (b - a) * t);
            }
            self.values = v;
            if t >= 1.0 {
                self.current_snapshot = *to;
                self.transition = None;
            }
        }
    }

    /// Run group `g`'s effect chain on its bus (stereo, n frames).
    pub(crate) fn process_group(&mut self, g: usize) {
        let gain = self.group_gain(g);
        let n_fx = self.groups[g].effects.len();
        let bypass_all = self.groups[g].bypass_effects;
        let (mut ie, mut ir, mut il) = (0, 0, 0);
        for e in 0..n_fx {
            let name = self.groups[g].effects[e].name.clone();
            let bypass = bypass_all || self.groups[g].effects[e].bypass;
            let p: Vec<f32> = self.groups[g].effects[e].params.iter().map(|guid| self.value(guid, f32::NAN)).collect();
            let pv = |i: usize, d: f32| p.get(i).copied().filter(|v| !v.is_nan()).unwrap_or(d);
            let gd = &mut self.groups[g];
            match name.as_str() {
                "Attenuation" => { for v in gd.bus.iter_mut() { *v *= gain; } }
                "Echo" => {
                    if gd.echo.len() <= ie { gd.echo.push(Echo::default()); }
                    if !bypass {
                        let (delay, decay, dry, wet) = (pv(0, 500.0), pv(1, 0.5), pv(3, 1.0), pv(4, 1.0));
                        gd.echo[ie].process(&mut gd.bus, delay, decay, dry, wet);
                    }
                    ie += 1;
                }
                "SFX Reverb" => {
                    if gd.reverb.len() <= ir { gd.reverb.push(Box::new(Reverb::new())); }
                    if !bypass {
                        let rp = ReverbParams {
                            dry_level: pv(0, 0.0),
                            room: pv(1, -10000.0),
                            room_hf: pv(2, 0.0),
                            decay_time: pv(3, 1.0),
                            decay_hf_ratio: pv(4, 0.5),
                            reflections_level: pv(5, -10000.0),
                            reflections_delay: pv(6, 0.02),
                            reverb_level: pv(7, 0.0),
                            reverb_delay: pv(8, 0.04),
                            diffusion: pv(9, 100.0),
                            density: pv(10, 100.0),
                            hf_reference: pv(11, 5000.0),
                            room_lf: pv(12, 0.0),
                            lf_reference: pv(13, 250.0),
                        };
                        gd.reverb[ir].set(&rp);
                        let mut scratch = std::mem::take(&mut gd.scratch);
                        gd.reverb[ir].process_insert(&mut gd.bus, &mut scratch);
                        gd.scratch = scratch;
                    }
                    ir += 1;
                }
                "Lowpass Simple" | "Lowpass" => {
                    if gd.lowpass.len() <= il { gd.lowpass.push(LowPass::default()); }
                    if !bypass {
                        gd.lowpass[il].set(pv(0, 5000.0), if name == "Lowpass" { pv(1, 1.0) } else { 1.0 });
                        gd.lowpass[il].process(&mut gd.bus);
                    }
                    il += 1;
                }
                _ => {} // unsupported effect: pass through
            }
        }
        // A group without an Attenuation effect still applies its volume.
        if !self.groups[g].effects.iter().any(|e| e.name == "Attenuation") {
            for v in self.groups[g].bus.iter_mut() { *v *= gain; }
        }
    }

    // ------------------------------------------------------------ UnityEngine.Audio.AudioMixer API

    /// `mixer.SetFloat(name, dB-or-value)`: false if no exposed parameter has that name.
    pub fn set_float(self: &Gc<Self>, name: &str, v: f32) -> bool {
        let s = self.m();
        let Some(g) = s.exposed.iter().find(|e| e.0 == name).map(|e| e.1.clone()) else { return false };
        s.overrides.insert(g, v);
        true
    }
    pub fn get_float(self: &Gc<Self>, name: &str) -> Option<f32> {
        let s = self.m();
        let g = s.exposed.iter().find(|e| e.0 == name)?.1.clone();
        Some(s.value(&g, 0.0))
    }
    pub fn clear_float(self: &Gc<Self>, name: &str) -> bool {
        let s = self.m();
        let Some(g) = s.exposed.iter().find(|e| e.0 == name).map(|e| e.1.clone()) else { return false };
        s.overrides.remove(&g);
        true
    }
    /// `FindMatchingGroups(subPath)`: groups whose path (Master/A/B) contains `sub_path`, case-insensitive.
    pub fn find_matching_groups(self: &Gc<Self>, sub_path: &str) -> Vec<Gc<AudioMixerGroup>> {
        let s = self.m();
        let want = sub_path.to_lowercase();
        let mut out = Vec::new();
        for i in 0..s.groups.len() {
            let mut path = s.groups[i].name.clone();
            let mut p = s.groups[i].parent;
            while let Some(x) = p {
                path = format!("{}/{}", s.groups[x].name, path);
                p = s.groups[x].parent;
            }
            if path.to_lowercase().contains(&want) {
                out.push(Gc::new(AudioMixerGroup { name: s.groups[i].name.clone(), audio_mixer: self.clone(), index: i }));
            }
        }
        out
    }
    pub fn master_group(self: &Gc<Self>) -> Gc<AudioMixerGroup> {
        Gc::new(AudioMixerGroup { name: self.groups[0].name.clone(), audio_mixer: self.clone(), index: 0 })
    }
    pub fn find_snapshot(self: &Gc<Self>, name: &str) -> Option<Gc<AudioMixerSnapshot>> {
        let i = self.snapshots.iter().position(|s| s.name == name)?;
        Some(Gc::new(AudioMixerSnapshot { name: name.to_string(), audio_mixer: self.clone(), index: i }))
    }
    pub fn current_snapshot(&self) -> usize { self.current_snapshot }
}

impl AudioMixerSnapshot {
    /// `snapshot.TransitionTo(timeToReach)`.
    pub fn transition_to(self: &Gc<Self>, time: f32) {
        let m = self.audio_mixer.m();
        let from = m.values.clone();
        m.transition = Some((from, self.index, time.max(0.0), time.max(0.0)));
        m.update(0.0);
    }
}
