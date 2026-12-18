//! Native check: decodes every AudioClip in a pack the way the games load them (ogg / wav / mp3) and lists
//! the ones that fail, are empty or are in a format the loaders skip.
//! `cargo run --release --example audio_check -- ../run/data/btb1.pak`
use btb_core::engine::assets;

fn main() {
    let path = std::env::args().nth(1).unwrap_or_else(|| "../run/data/btb2.pak".into());
    assets::open(&path).expect("open pack");
    let pack = assets::pack().expect("pack");
    let (mut n, mut bad) = (0, 0);
    let mut formats: std::collections::BTreeMap<String, usize> = Default::default();
    for e in 0..pack.entries.len() as u32 {
        if assets::entry_kind(e) != assets::KIND_AUDIO { continue; }
        let Some(c) = assets::audio_clip(e) else { println!("BAD entry {e}: no clip data"); bad += 1; continue };
        n += 1;
        *formats.entry(c.format.clone()).or_default() += 1;
        let data = c.data();
        let r = match c.format.as_str() {
            "ogg" => btb_core::engine::audio::AudioClip::from_ogg(&c.name, data.to_vec()).map(|g| g.samples()),
            "wav" => btb_core::engine::audio::AudioClip::from_wav(&c.name, &data).map(|g| g.samples()),
            "mp3" => btb_core::engine::audio::AudioClip::from_mp3(&c.name, data.to_vec()).map(|g| g.samples()),
            f => Err(format!("format {f} not loaded by the games")),
        };
        match r {
            Ok(0) => { println!("BAD {} ({}): 0 samples, {} bytes", c.name, c.format, data.len()); bad += 1; }
            Ok(_) => {}
            Err(err) => { println!("BAD {} ({}): {err}", c.name, c.format); bad += 1; }
        }
    }
    println!("clips {n}, bad {bad}, formats {:?}", formats);
}
