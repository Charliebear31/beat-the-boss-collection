//! UnityEngine audio: AudioClip, AudioSource, AudioListener, AudioLowPassFilter, AudioReverbFilter,
//! AudioReverbZone, AudioMixer (audio/mixer.rs), AudioSettings.dspTime, and the software mixer the host
//! pulls 48 kHz stereo i16 from (lib.rs jg_audio_mix -> `mix`).
//!
//! Design (Wii U CPU through wasm2c, so cheap):
//! - Clips are 16-bit PCM at their own rate. Short clips are decoded whole when created (Unity's
//!   DecompressOnLoad); clips whose PCM would exceed `STREAM_THRESHOLD_BYTES` stay compressed in memory
//!   and every voice playing one streams it through its own Vorbis decoder (`decode::StreamWindow`),
//!   with exact seeking (`time =`) and backwards playback (negative pitch).
//! - `update()` runs once per game frame (end of engine::tick): listener, filters, reverb zones, and
//!   each playing source's 2x2 gain matrix (volume, 2D pan / 3D pan + rolloff, spatial blend), wet send
//!   and bus. `mix()` runs per host block: voices resample linearly (32.32 fixed-point position, any
//!   pitch incl. negative and 0), gains ramp across the block, f32 accumulate, clamp to i16.
//! - Voice limit (Unity's 32 real voices): sources are ranked by priority then audibility; the rest
//!   run virtual (position advances, no decode/mix), like Unity.
//! - Listener effects (AudioLowPassFilter / AudioReverbFilter on the listener's GameObject) process the
//!   main bus; sources with bypassListenerEffects go to a bus after them. AudioReverbZones feed one
//!   global reverb with each source's reverbZoneMix send. A source's own AudioLowPassFilter runs on that
//!   source. Doppler is not simulated (dopplerLevel is stored only).
//! - Ported code calls methods as `asrc.play()`, `asrc.set_time(t)` on a `Gc<AudioSource>` (porting rule:
//!   `self: &Gc<Self>`); plain fields (volume, pitch, loop_, min_distance...) are assigned directly.

pub mod decode;
pub mod dsp;
pub mod mixer;

pub use dsp::{FftWindow, ReverbParams};
pub use mixer::{AudioMixer, AudioMixerGroup, AudioMixerSnapshot};

use super::gc::{Gc, WeakGc};
use super::scene::{self, Base, Component, GameObject};
use decode::{StreamWindow, VorbisInfo};
use dsp::{LowPass, Reverb};
use glam::{Quat, Vec3};
use std::cell::RefCell;
use std::rc::Rc;

pub const OUTPUT_RATE: u32 = 48000;
/// The mixer works in blocks of at most this many frames (the host pulls 1024).
pub const BLOCK: usize = 1024;
/// Clips whose decoded PCM is larger than this are streamed (kept as Vorbis in memory).
pub const STREAM_THRESHOLD_BYTES: usize = 1536 * 1024;
/// Unity's default AudioSettings real voice count.
pub const DEFAULT_REAL_VOICES: usize = 32;
const CAPTURE_FRAMES: usize = 2048;
const FIX: f64 = 4294967296.0;

// ======================================================================== AnimationCurve (audio curves)

/// AudioSource curves are plain AnimationCurves (engine/curves.rs); `Curve`/`Key` kept as aliases.
pub use super::curves::{AnimationCurve as Curve, Keyframe as Key};

/// AudioSource's default rolloffCustomCurve: Unity's linear 1 -> 0 over distance/maxDistance.
fn default_rolloff() -> Curve { Curve::linear(0.0, 1.0, 1.0, 0.0) }

// ======================================================================== AudioClip

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum AudioClipLoadType {
    DecompressOnLoad,
    CompressedInMemory,
    Streaming,
}

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum AudioDataLoadState {
    Unloaded,
    Loading,
    Loaded,
    Failed,
}

enum ClipData {
    Pcm(Vec<i16>),
    Stream(Rc<VorbisInfo>),
    /// Unloaded (UnloadAudioData) but reloadable from the compressed bytes.
    Unloaded,
}

/// UnityEngine.AudioClip.
pub struct AudioClip {
    pub name: String,
    channels: u32,
    frequency: u32,
    samples: u64,
    pub load_type: AudioClipLoadType,
    data: ClipData,
    /// Compressed source (Vorbis) kept for streaming and for reloading.
    vorbis: Option<Rc<VorbisInfo>>,
}

/// MP3 bytes -> (channels, rate, interleaved i16 PCM; stereo kept, more channels down-mixed to 2).
pub fn decode_mp3(bytes: Vec<u8>) -> Result<(u32, u32, Vec<i16>), String> {
    use symphonia_bundle_mp3::{MpaDecoder, MpaReader};
    use symphonia_core::audio::SampleBuffer;
    use symphonia_core::codecs::{Decoder, DecoderOptions};
    use symphonia_core::formats::{FormatOptions, FormatReader};
    use symphonia_core::io::MediaSourceStream;
    let mss = MediaSourceStream::new(Box::new(std::io::Cursor::new(bytes)), Default::default());
    let mut reader = MpaReader::try_new(mss, &FormatOptions::default()).map_err(|e| format!("mp3: {e}"))?;
    let params = reader.default_track().ok_or("mp3: no track")?.codec_params.clone();
    let mut dec = MpaDecoder::try_new(&params, &DecoderOptions::default()).map_err(|e| format!("mp3: {e}"))?;
    let (mut ch, mut rate) = (params.channels.map(|c| c.count() as u32).unwrap_or(2), params.sample_rate.unwrap_or(44100));
    let mut pcm: Vec<i16> = Vec::new();
    while let Ok(p) = reader.next_packet() {
        let buf = match dec.decode(&p) {
            Ok(b) => b,
            // A damaged frame is skipped, like players do.
            Err(symphonia_core::errors::Error::DecodeError(_)) => continue,
            Err(e) => return Err(format!("mp3: {e}")),
        };
        let spec = *buf.spec();
        ch = spec.channels.count() as u32;
        rate = spec.rate;
        let mut sb = SampleBuffer::<i16>::new(buf.capacity() as u64, spec);
        sb.copy_interleaved_ref(buf);
        if ch <= 2 {
            pcm.extend_from_slice(sb.samples());
        } else {
            for f in sb.samples().chunks_exact(ch as usize) { pcm.push(f[0]); pcm.push(f[1]); }
        }
    }
    let ch = ch.clamp(1, 2);
    if pcm.is_empty() { return Err("mp3: no audio frames".into()); }
    Ok((ch, rate, pcm))
}

impl AudioClip {
    /// An Ogg Vorbis clip: decoded now if small, else streamed.
    pub fn from_ogg(name: &str, bytes: Vec<u8>) -> Result<Gc<AudioClip>, String> {
        let info = Rc::new(VorbisInfo::parse(bytes.into())?);
        let pcm_bytes = info.frames as usize * info.channels as usize * 2;
        let stream = pcm_bytes > STREAM_THRESHOLD_BYTES;
        let mut c = AudioClip {
            name: name.to_string(),
            channels: info.channels,
            frequency: info.rate,
            samples: info.frames,
            load_type: if stream { AudioClipLoadType::Streaming } else { AudioClipLoadType::DecompressOnLoad },
            data: ClipData::Unloaded,
            vorbis: Some(info),
        };
        c.load_audio_data();
        Ok(Gc::new(c))
    }

    /// Ogg Vorbis forced to a load type (tests / converter overrides).
    pub fn from_ogg_as(name: &str, bytes: Vec<u8>, load_type: AudioClipLoadType) -> Result<Gc<AudioClip>, String> {
        let c = AudioClip::from_ogg(name, bytes)?;
        {
            let m = c.m();
            if m.load_type != load_type {
                m.load_type = load_type;
                m.data = ClipData::Unloaded;
                m.load_audio_data();
            }
        }
        Ok(c)
    }

    pub fn from_wav(name: &str, bytes: &[u8]) -> Result<Gc<AudioClip>, String> {
        let (ch, rate, pcm) = decode::parse_wav(bytes)?;
        Ok(AudioClip::from_pcm(name, ch, rate, pcm))
    }

    /// From interleaved 16-bit PCM (1 or 2 channels).
    pub fn from_pcm(name: &str, channels: u32, frequency: u32, pcm: Vec<i16>) -> Gc<AudioClip> {
        let channels = channels.clamp(1, 2);
        Gc::new(AudioClip {
            name: name.to_string(),
            channels,
            frequency: frequency.max(1),
            samples: (pcm.len() / channels as usize) as u64,
            load_type: AudioClipLoadType::DecompressOnLoad,
            data: ClipData::Pcm(pcm),
            vorbis: None,
        })
    }

    /// An MP3 (MPEG-1/2 layer III) clip, decoded now to 16-bit PCM (symphonia's decoder).
    pub fn from_mp3(name: &str, bytes: Vec<u8>) -> Result<Gc<AudioClip>, String> {
        let (ch, rate, pcm) = decode_mp3(bytes)?;
        Ok(AudioClip::from_pcm(name, ch, rate, pcm))
    }

    /// Read a .ogg, .wav or .mp3 through the host file system (WASI root), named after the file.
    pub fn load(path: &str) -> Result<Gc<AudioClip>, String> {
        let bytes = std::fs::read(path).map_err(|e| format!("{path}: {e}"))?;
        let file = path.rsplit(['/', '\\']).next().unwrap_or(path);
        let name = file.rsplit_once('.').map(|x| x.0).unwrap_or(file);
        let lower = path.to_ascii_lowercase();
        if lower.ends_with(".wav") {
            AudioClip::from_wav(name, &bytes)
        } else if lower.ends_with(".mp3") || lower.ends_with(".mp2") {
            AudioClip::from_mp3(name, bytes)
        } else {
            AudioClip::from_ogg(name, bytes)
        }
    }

    /// `AudioClip.Create(name, lengthSamples, channels, frequency, stream)` (silent, fill with SetData).
    pub fn create(name: &str, length_samples: usize, channels: u32, frequency: u32, _stream: bool) -> Gc<AudioClip> {
        AudioClip::from_pcm(name, channels, frequency, vec![0; length_samples * channels.clamp(1, 2) as usize])
    }

    pub fn length(&self) -> f32 { self.samples as f32 / self.frequency as f32 }
    pub fn samples(&self) -> u64 { self.samples }
    pub fn frequency(&self) -> u32 { self.frequency }
    pub fn channels(&self) -> u32 { self.channels }
    pub fn is_streaming(&self) -> bool { matches!(self.data, ClipData::Stream(_)) }
    pub fn load_state(&self) -> AudioDataLoadState {
        match self.data {
            ClipData::Unloaded => AudioDataLoadState::Unloaded,
            _ => AudioDataLoadState::Loaded,
        }
    }
    /// Bytes of memory held by the decoded or compressed data.
    pub fn memory_bytes(&self) -> usize {
        match &self.data {
            ClipData::Pcm(p) => p.len() * 2,
            ClipData::Stream(v) => v.bytes.len(),
            ClipData::Unloaded => 0,
        }
    }
    pub fn load_audio_data(&mut self) -> bool {
        if !matches!(self.data, ClipData::Unloaded) { return true; }
        let Some(v) = self.vorbis.clone() else { return false };
        self.data = if self.load_type == AudioClipLoadType::DecompressOnLoad { ClipData::Pcm(v.decode_all()) } else { ClipData::Stream(v) };
        true
    }
    /// Frees the decoded PCM (a Vorbis clip can be loaded again).
    pub fn unload_audio_data(&mut self) -> bool {
        if self.vorbis.is_none() { return false; }
        self.data = ClipData::Unloaded;
        true
    }
    /// `GetData(float[] data, int offsetSamples)` (decoded clips only).
    pub fn get_data(&self, out: &mut [f32], offset_samples: usize) -> bool {
        let ClipData::Pcm(p) = &self.data else { return false };
        let ch = self.channels as usize;
        for (i, o) in out.iter_mut().enumerate() {
            let idx = (offset_samples * ch + i) % p.len().max(1);
            *o = p.get(idx).copied().unwrap_or(0) as f32 / 32768.0;
        }
        true
    }
    /// `SetData(float[] data, int offsetSamples)` (decoded clips only).
    pub fn set_data(&mut self, data: &[f32], offset_samples: usize) -> bool {
        let ch = self.channels as usize;
        let ClipData::Pcm(p) = &mut self.data else { return false };
        let n = p.len().max(1);
        for (i, v) in data.iter().enumerate() {
            p[(offset_samples * ch + i) % n] = (v.clamp(-1.0, 1.0) * 32767.0) as i16;
        }
        true
    }
}

// ======================================================================== AudioSource

#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum AudioRolloffMode {
    #[default]
    Logarithmic,
    Linear,
    Custom,
}

struct Voice {
    clip: Gc<AudioClip>,
    /// Frame position, 32.32 fixed point (negative pitch walks it down).
    pos: i64,
    /// Output frames still to wait (PlayDelayed / PlayScheduled).
    delay: u64,
    /// dspTime frame to stop at (SetScheduledEndTime).
    end_at: Option<u64>,
    vol_scale: f32,
    reader: Option<Box<StreamWindow>>,
    /// Times run_voice skipped forward to a streamed window that started after the read position (logged once).
    stream_misses: u8,
}

impl Voice {
    fn new(clip: Gc<AudioClip>, frame: i64, vol_scale: f32) -> Voice {
        Voice { clip, pos: frame << 32, delay: 0, end_at: None, vol_scale, reader: None, stream_misses: 0 }
    }
}

#[derive(Clone, Copy, PartialEq)]
enum Bus {
    Main,
    Bypass,
}

struct Capture {
    buf: Vec<f32>,
    pos: usize,
}

struct SrcState {
    main: Option<Voice>,
    paused: bool,
    /// Where the next Play starts (set by `time =` while stopped); frames.
    start_frame: i64,
    one_shots: Vec<Voice>,
    registered: bool,
    mat: [f32; 4],
    prev_mat: [f32; 4],
    fresh: bool,
    send: f32,
    bus: Bus,
    group: Option<Gc<AudioMixerGroup>>,
    rate_mul: f32,
    lowpass: Option<(f32, f32)>,
    lp: LowPass,
    capture: Option<Box<Capture>>,
    audibility: f32,
    listener_paused: bool,
    is_virtual: bool,
    destroy_when_done: bool,
}

impl Default for SrcState {
    fn default() -> Self {
        SrcState {
            main: None,
            paused: false,
            start_frame: 0,
            one_shots: Vec::new(),
            registered: false,
            mat: [0.0; 4],
            prev_mat: [0.0; 4],
            fresh: true,
            send: 0.0,
            bus: Bus::Main,
            group: None,
            rate_mul: 1.0,
            lowpass: None,
            lp: LowPass::default(),
            capture: None,
            audibility: 0.0,
            listener_paused: false,
            is_virtual: false,
            destroy_when_done: false,
        }
    }
}

/// UnityEngine.AudioSource. Field names follow the C# properties (`loop` is `loop_`).
pub struct AudioSource {
    pub base: Base,
    clip: Option<Gc<AudioClip>>,
    pub output_audio_mixer_group: Option<Gc<AudioMixerGroup>>,
    pub play_on_awake: bool,
    /// 0..1 (clamped when mixed, as Unity clamps on set).
    pub volume: f32,
    /// -3..3 (clamped when mixed). Negative plays backwards.
    pub pitch: f32,
    pub loop_: bool,
    pub mute: bool,
    pub spatialize: bool,
    pub spatialize_post_effects: bool,
    /// 0 = most important .. 256.
    pub priority: i32,
    pub doppler_level: f32,
    pub min_distance: f32,
    pub max_distance: f32,
    pub pan_stereo: f32,
    pub rolloff_mode: AudioRolloffMode,
    pub bypass_effects: bool,
    pub bypass_listener_effects: bool,
    pub bypass_reverb_zones: bool,
    pub ignore_listener_volume: bool,
    pub ignore_listener_pause: bool,
    /// Custom rolloff over distance / maxDistance.
    pub rolloff_custom_curve: Curve,
    /// spatialBlend over distance / maxDistance (one key = constant spatialBlend).
    pub pan_level_custom_curve: Curve,
    /// spread / 360 over distance / maxDistance.
    pub spread_custom_curve: Curve,
    pub reverb_zone_mix_custom_curve: Curve,
    st: SrcState,
}

impl Default for AudioSource {
    fn default() -> Self { AudioSource::new() }
}

impl AudioSource {
    /// `AddComponent<AudioSource>()` defaults.
    pub fn new() -> AudioSource {
        AudioSource {
            base: Base::default(),
            clip: None,
            output_audio_mixer_group: None,
            play_on_awake: true,
            volume: 1.0,
            pitch: 1.0,
            loop_: false,
            mute: false,
            spatialize: false,
            spatialize_post_effects: false,
            priority: 128,
            doppler_level: 1.0,
            min_distance: 1.0,
            max_distance: 500.0,
            pan_stereo: 0.0,
            rolloff_mode: AudioRolloffMode::Logarithmic,
            bypass_effects: false,
            bypass_listener_effects: false,
            bypass_reverb_zones: false,
            ignore_listener_volume: false,
            ignore_listener_pause: false,
            rolloff_custom_curve: default_rolloff(),
            pan_level_custom_curve: Curve::single(0.0),
            spread_custom_curve: Curve::single(0.0),
            reverb_zone_mix_custom_curve: Curve::single(1.0),
            st: SrcState::default(),
        }
    }

    pub fn clip(&self) -> Option<Gc<AudioClip>> { self.clip.clone() }
    /// `asrc.clip = c`: a different clip stops the source (Unity).
    pub fn set_clip(self: &Gc<Self>, c: Option<Gc<AudioClip>>) {
        let s = self.m();
        let same = match (&s.clip, &c) { (Some(a), Some(b)) => Gc::ptr_eq(a, b), (None, None) => true, _ => false };
        if !same {
            s.st.main = None;
            s.st.paused = false;
            s.st.start_frame = 0;
        }
        s.clip = c;
    }

    pub fn spatial_blend(&self) -> f32 { self.pan_level_custom_curve.constant_value() }
    pub fn set_spatial_blend(&mut self, v: f32) { self.pan_level_custom_curve = Curve::single(v.clamp(0.0, 1.0)); }
    pub fn spread(&self) -> f32 { self.spread_custom_curve.constant_value() * 360.0 }
    pub fn set_spread(&mut self, deg: f32) { self.spread_custom_curve = Curve::single(deg.clamp(0.0, 360.0) / 360.0); }
    pub fn reverb_zone_mix(&self) -> f32 { self.reverb_zone_mix_custom_curve.constant_value() }
    pub fn set_reverb_zone_mix(&mut self, v: f32) { self.reverb_zone_mix_custom_curve = Curve::single(v.clamp(0.0, 1.1)); }

    fn clip_frames(&self) -> i64 { self.clip.as_ref().map(|c| c.samples as i64).unwrap_or(0) }

    /// `asrc.time` (seconds).
    pub fn time(&self) -> f32 {
        let Some(c) = &self.clip else { return 0.0 };
        let f = match &self.st.main {
            Some(v) => v.pos as f64 / FIX,
            None => self.st.start_frame as f64,
        };
        (f / c.frequency as f64) as f32
    }
    pub fn set_time(self: &Gc<Self>, t: f32) {
        let s = self.m();
        let Some(c) = &s.clip else { return };
        let f = (t.max(0.0) as f64 * c.frequency as f64) as i64;
        s.set_frame(f);
    }
    /// `asrc.timeSamples`.
    pub fn time_samples(&self) -> i64 {
        match &self.st.main { Some(v) => v.pos >> 32, None => self.st.start_frame }
    }
    pub fn set_time_samples(self: &Gc<Self>, f: i64) { self.m().set_frame(f); }

    fn set_frame(&mut self, f: i64) {
        let n = self.clip_frames();
        let f = if n > 0 { f.clamp(0, n - 1) } else { 0 };
        self.st.start_frame = f;
        if let Some(v) = &mut self.st.main { v.pos = f << 32; }
    }

    pub fn is_playing(&self) -> bool { (self.st.main.is_some() && !self.st.paused) || !self.st.one_shots.is_empty() }
    /// True while the voice limit keeps this source silent.
    pub fn is_virtual(&self) -> bool { self.st.is_virtual }

    fn start(self: &Gc<Self>, delay: u64) {
        let s = self.m();
        let Some(clip) = s.clip.clone() else { return };
        clip.m().load_audio_data();
        let mut f = s.st.start_frame;
        if s.pitch < 0.0 && f == 0 { f = clip.samples as i64 - 1; }
        let mut v = Voice::new(clip, f.max(0), 1.0);
        v.delay = delay;
        s.st.main = Some(v);
        s.st.start_frame = 0;
        s.st.paused = false;
        register(self);
    }
    /// `Play()`.
    pub fn play(self: &Gc<Self>) { self.start(0); }
    /// `PlayDelayed(seconds)`.
    pub fn play_delayed(self: &Gc<Self>, delay: f32) { self.start((delay.max(0.0) * OUTPUT_RATE as f32) as u64); }
    /// `PlayScheduled(dspTime)`.
    pub fn play_scheduled(self: &Gc<Self>, time: f64) {
        let at = (time * OUTPUT_RATE as f64) as i64;
        let now = with(|st| st.dsp) as i64;
        self.start((at - now).max(0) as u64);
    }
    /// `SetScheduledEndTime(dspTime)`.
    pub fn set_scheduled_end_time(self: &Gc<Self>, time: f64) {
        if let Some(v) = &mut self.m().st.main { v.end_at = Some((time.max(0.0) * OUTPUT_RATE as f64) as u64); }
    }
    pub fn stop(self: &Gc<Self>) {
        let s = self.m();
        s.st.main = None;
        s.st.one_shots.clear();
        s.st.paused = false;
        s.st.start_frame = 0;
    }
    pub fn pause(self: &Gc<Self>) { self.m().st.paused = true; }
    pub fn un_pause(self: &Gc<Self>) { self.m().st.paused = false; }
    /// `PlayOneShot(clip, volumeScale)`: overlapping, follows this source's position, volume and pitch.
    pub fn play_one_shot(self: &Gc<Self>, clip: &Gc<AudioClip>, volume_scale: f32) {
        let s = self.m();
        clip.m().load_audio_data();
        let f = if s.pitch < 0.0 { clip.samples as i64 - 1 } else { 0 };
        s.st.one_shots.push(Voice::new(clip.clone(), f.max(0), volume_scale));
        register(self);
    }

    /// `GetOutputData(samples, channel)`: the last samples.len() frames this source produced (after
    /// volume, panning and attenuation), oldest first.
    pub fn get_output_data(self: &Gc<Self>, out: &mut [f32], channel: usize) {
        let s = self.m();
        let silent = !s.is_playing() || s.st.is_virtual || s.st.listener_paused;
        let cap = s.st.capture.get_or_insert_with(|| Box::new(Capture { buf: vec![0.0; CAPTURE_FRAMES * 2], pos: 0 }));
        if silent {
            // Not producing sound: Unity reports silence (and the ring restarts clean).
            cap.buf.fill(0.0);
            out.fill(0.0);
            return;
        }
        let n = out.len().min(CAPTURE_FRAMES);
        let ch = channel.min(1);
        for (i, o) in out.iter_mut().enumerate().take(n) {
            let f = (cap.pos + CAPTURE_FRAMES - n + i) % CAPTURE_FRAMES;
            *o = cap.buf[f * 2 + ch];
        }
    }
    /// `GetSpectrumData(samples, channel, window)`: magnitudes of an FFT over the last 2 * samples.len()
    /// output frames (samples.len() a power of two, 64..1024).
    pub fn get_spectrum_data(self: &Gc<Self>, out: &mut [f32], channel: usize, window: FftWindow) {
        let n = out.len().next_power_of_two().clamp(64, CAPTURE_FRAMES / 2);
        let mut t = vec![0.0; n * 2];
        self.get_output_data(&mut t, channel);
        let mut spec = vec![0.0; n];
        dsp::spectrum(&t, &mut spec, window);
        for (o, v) in out.iter_mut().zip(spec) { *o = v; }
    }

    /// `AudioSource.PlayClipAtPoint(clip, position, volume)`: a temporary 3D source, destroyed when done.
    pub fn play_clip_at_point(clip: &Gc<AudioClip>, position: Vec3, volume: f32) -> Gc<GameObject> {
        let go = GameObject::new("One shot audio");
        go.transform.clone().local_position = position;
        let mut a = AudioSource::new();
        a.play_on_awake = false;
        a.set_spatial_blend(1.0);
        a.volume = volume;
        a.clip = Some(clip.clone());
        a.st.destroy_when_done = true;
        let src = scene::add_component(&go, a);
        src.play();
        go
    }

    /// Copy for Instantiate: serialized settings, no playback state.
    fn fresh_copy(&self) -> AudioSource {
        AudioSource {
            base: Base { enabled: self.base.enabled, ..Base::default() },
            clip: self.clip.clone(),
            output_audio_mixer_group: self.output_audio_mixer_group.clone(),
            play_on_awake: self.play_on_awake,
            volume: self.volume,
            pitch: self.pitch,
            loop_: self.loop_,
            mute: self.mute,
            spatialize: self.spatialize,
            spatialize_post_effects: self.spatialize_post_effects,
            priority: self.priority,
            doppler_level: self.doppler_level,
            min_distance: self.min_distance,
            max_distance: self.max_distance,
            pan_stereo: self.pan_stereo,
            rolloff_mode: self.rolloff_mode,
            bypass_effects: self.bypass_effects,
            bypass_listener_effects: self.bypass_listener_effects,
            bypass_reverb_zones: self.bypass_reverb_zones,
            ignore_listener_volume: self.ignore_listener_volume,
            ignore_listener_pause: self.ignore_listener_pause,
            rolloff_custom_curve: self.rolloff_custom_curve.clone(),
            pan_level_custom_curve: self.pan_level_custom_curve.clone(),
            spread_custom_curve: self.spread_custom_curve.clone(),
            reverb_zone_mix_custom_curve: self.reverb_zone_mix_custom_curve.clone(),
            st: SrcState::default(),
        }
    }
}

impl Component for AudioSource {
    crate::component_base!(AudioSource, 0);
    fn on_enable(self: Gc<Self>) {
        if self.play_on_awake && self.clip.is_some() { self.play(); }
    }
    fn on_disable(self: Gc<Self>) { self.stop(); }
    fn on_destroy(self: Gc<Self>) { self.stop(); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(self.fresh_copy())) }
}

// ======================================================================== AudioListener + filters

/// UnityEngine.AudioListener. The static volume/pause live in the mixer state.
#[derive(Clone, Default)]
pub struct AudioListener {
    pub base: Base,
}

impl AudioListener {
    pub fn new() -> AudioListener { AudioListener::default() }
    /// `AudioListener.volume`.
    pub fn volume() -> f32 { with(|s| s.volume) }
    pub fn set_volume(v: f32) { with(|s| s.volume = v.clamp(0.0, 1.0)) }
    /// `AudioListener.pause`.
    pub fn pause() -> bool { with(|s| s.pause) }
    pub fn set_pause(v: bool) { with(|s| s.pause = v) }
}

impl Component for AudioListener {
    crate::component_base!(AudioListener, 0);
    fn on_enable(self: Gc<Self>) {
        let w = self.downgrade();
        with(|s| s.listeners.push(w));
    }
    fn on_disable(self: Gc<Self>) {
        let a = self.addr();
        with(|s| s.listeners.retain(|l| l.upgrade().map(|x| x.addr() != a).unwrap_or(false)));
    }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(AudioListener::default())) }
}

/// UnityEngine.AudioLowPassFilter. On the listener's GameObject it filters everything heard; on a
/// source's GameObject, that source.
#[derive(Clone)]
pub struct AudioLowPassFilter {
    pub base: Base,
    pub cutoff_frequency: f32,
    pub lowpass_resonance_q: f32,
}

impl Default for AudioLowPassFilter {
    fn default() -> Self { AudioLowPassFilter { base: Base::default(), cutoff_frequency: 5000.0, lowpass_resonance_q: 1.0 } }
}

impl Component for AudioLowPassFilter {
    crate::component_base!(AudioLowPassFilter, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        Some(Box::new(AudioLowPassFilter { base: Base { enabled: self.base.enabled, ..Base::default() }, ..*self }))
    }
}

/// UnityEngine.AudioReverbFilter (on the listener's GameObject: reverb on everything heard).
#[derive(Clone)]
pub struct AudioReverbFilter {
    pub base: Base,
    reverb_preset: i32,
    pub params: ReverbParams,
}

impl Default for AudioReverbFilter {
    /// Unity's AddComponent defaults: preset User with the ReverbParams::default() values.
    fn default() -> Self { AudioReverbFilter { base: Base::default(), reverb_preset: 27, params: ReverbParams::default() } }
}

impl AudioReverbFilter {
    pub fn reverb_preset(&self) -> i32 { self.reverb_preset }
    /// `reverbPreset = AudioReverbPreset.X` (enum number); User (27) keeps the current values.
    pub fn set_reverb_preset(&mut self, p: i32) {
        self.reverb_preset = p;
        if let Some(v) = dsp::reverb_preset(p) {
            let dry = self.params.dry_level;
            self.params = v;
            self.params.dry_level = dry;
        }
    }
}

impl Component for AudioReverbFilter {
    crate::component_base!(AudioReverbFilter, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        Some(Box::new(AudioReverbFilter { base: Base { enabled: self.base.enabled, ..Base::default() }, ..*self }))
    }
}

/// UnityEngine.AudioReverbZone: full reverb inside minDistance, fading out to maxDistance.
#[derive(Clone)]
pub struct AudioReverbZone {
    pub base: Base,
    pub min_distance: f32,
    pub max_distance: f32,
    reverb_preset: i32,
    pub params: ReverbParams,
}

impl Default for AudioReverbZone {
    fn default() -> Self {
        let mut z = AudioReverbZone { base: Base::default(), min_distance: 10.0, max_distance: 15.0, reverb_preset: 1, params: ReverbParams::default() };
        z.set_reverb_preset(1);
        z
    }
}

impl AudioReverbZone {
    pub fn reverb_preset(&self) -> i32 { self.reverb_preset }
    pub fn set_reverb_preset(&mut self, p: i32) {
        self.reverb_preset = p;
        if let Some(v) = dsp::reverb_preset(p) { self.params = v; }
    }
}

impl Component for AudioReverbZone {
    crate::component_base!(AudioReverbZone, 0);
    fn on_enable(self: Gc<Self>) {
        let w = self.downgrade();
        with(|s| s.zones.push(w));
    }
    fn on_disable(self: Gc<Self>) {
        let a = self.addr();
        with(|s| s.zones.retain(|l| l.upgrade().map(|x| x.addr() != a).unwrap_or(false)));
    }
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        Some(Box::new(AudioReverbZone { base: Base { enabled: self.base.enabled, ..Base::default() }, ..*self }))
    }
}

/// UnityEngine.AudioSettings.
pub struct AudioSettings;
impl AudioSettings {
    /// `AudioSettings.dspTime`: seconds of audio mixed so far.
    pub fn dsp_time() -> f64 { with(|s| s.dsp) as f64 / OUTPUT_RATE as f64 }
    pub fn output_sample_rate() -> u32 { OUTPUT_RATE }
    /// Real (mixed) voice limit; the rest run virtual.
    pub fn set_real_voices(n: usize) { with(|s| s.real_voices = n.max(1)) }
}

// ======================================================================== mixer state

struct State {
    volume: f32,
    pause: bool,
    dsp: u64,
    real_voices: usize,
    sources: Vec<WeakGc<AudioSource>>,
    listeners: Vec<WeakGc<AudioListener>>,
    zones: Vec<WeakGc<AudioReverbZone>>,
    mixers: Vec<WeakGc<AudioMixer>>,
    // per-frame listener results
    lis_lowpass: Option<(f32, f32)>,
    lis_reverb: Option<ReverbParams>,
    zone: Option<ReverbParams>,
    // buffers / effect state
    main: Vec<f32>,
    bypass: Vec<f32>,
    send: Vec<f32>,
    voice: Vec<f32>,
    scratch: Vec<f32>,
    lis_lp: LowPass,
    lis_rev: Box<Reverb>,
    zone_rev: Box<Reverb>,
    /// Voices mixed in the last block (stats / tests).
    pub_real: usize,
    pub_virtual: usize,
}

thread_local! {
    static STATE: RefCell<State> = RefCell::new(State {
        volume: 1.0,
        pause: false,
        dsp: 0,
        real_voices: DEFAULT_REAL_VOICES,
        sources: Vec::new(),
        listeners: Vec::new(),
        zones: Vec::new(),
        mixers: Vec::new(),
        lis_lowpass: None,
        lis_reverb: None,
        zone: None,
        main: Vec::new(),
        bypass: Vec::new(),
        send: Vec::new(),
        voice: Vec::new(),
        scratch: Vec::new(),
        lis_lp: LowPass::default(),
        lis_rev: Box::new(Reverb::new()),
        zone_rev: Box::new(Reverb::new()),
        pub_real: 0,
        pub_virtual: 0,
    });
}

fn with<R>(f: impl FnOnce(&mut State) -> R) -> R { STATE.with(|s| f(&mut s.borrow_mut())) }

fn register(src: &Gc<AudioSource>) {
    let s = src.m();
    if s.st.registered { return; }
    s.st.registered = true;
    s.st.fresh = true;
    let w = src.downgrade();
    with(|st| st.sources.push(w));
}

/// Registers a mixer so its snapshot transitions advance and its groups are mixed.
pub fn register_mixer(m: &Gc<AudioMixer>) {
    let w = m.downgrade();
    with(|st| {
        st.mixers.retain(|x| x.upgrade().is_some());
        if !st.mixers.iter().any(|x| x.upgrade().map(|y| Gc::ptr_eq(&y, m)).unwrap_or(false)) { st.mixers.push(w); }
    });
}

/// (real, virtual) voices in the last mixed block.
pub fn voice_stats() -> (usize, usize) { with(|s| (s.pub_real, s.pub_virtual)) }

/// Forget every source, listener and zone (scene unload / tests).
pub fn reset() {
    with(|s| {
        s.sources.clear();
        s.listeners.clear();
        s.zones.clear();
        s.mixers.clear();
        s.volume = 1.0;
        s.pause = false;
        s.lis_lp.reset();
        s.lis_rev = Box::new(Reverb::new());
        s.zone_rev = Box::new(Reverb::new());
    });
}

fn go_active(b: &Base) -> bool { b.enabled && !b.destroyed && b.game_object.upgrade().map(|g| g.active_in_hierarchy()).unwrap_or(false) }

/// Per game frame: listener, filters, zones, and every playing source's gains.
pub fn update(dt: f32) {
    let (sources, listeners, zones, mixers, volume, pause) =
        with(|s| (s.sources.clone(), s.listeners.clone(), s.zones.clone(), s.mixers.clone(), s.volume, s.pause));

    // Listener.
    let lis = listeners.iter().filter_map(|l| l.upgrade()).find(|l| go_active(&l.base));
    let (lpos, lrot_inv) = match &lis {
        Some(l) => {
            let t = l.base.transform();
            (t.position(), t.rotation().inverse())
        }
        None => (Vec3::ZERO, Quat::IDENTITY),
    };
    let mut lis_lowpass = None;
    let mut lis_reverb = None;
    if let Some(l) = &lis {
        let go = l.base.game_object();
        if let Some(f) = go.get_component::<AudioLowPassFilter>() {
            if f.base.enabled { lis_lowpass = Some((f.cutoff_frequency, f.lowpass_resonance_q)); }
        }
        if let Some(f) = go.get_component::<AudioReverbFilter>() {
            if f.base.enabled { lis_reverb = Some(f.params); }
        }
    }
    // Reverb zones: the strongest one around the listener.
    let mut zone: Option<(ReverbParams, f32)> = None;
    for z in zones.iter().filter_map(|z| z.upgrade()) {
        if !go_active(&z.base) { continue; }
        let d = (z.base.transform().position() - lpos).length();
        let w = if d <= z.min_distance { 1.0 } else if d >= z.max_distance { 0.0 } else { (z.max_distance - d) / (z.max_distance - z.min_distance).max(1e-6) };
        if w > 0.0 && zone.map(|x| w > x.1).unwrap_or(true) { zone = Some((z.params, w)); }
    }
    let zone_w = zone.map(|z| z.1).unwrap_or(0.0);

    for m in mixers.iter().filter_map(|m| m.upgrade()) { m.m().update(dt); }

    // Sources.
    let mut keep = Vec::with_capacity(sources.len());
    for w in &sources {
        let Some(src) = w.upgrade() else { continue };
        let s = src.m();
        if s.base.destroyed { s.st.main = None; s.st.one_shots.clear(); }
        if s.st.main.is_none() && s.st.one_shots.is_empty() {
            s.st.registered = false;
            if s.st.destroy_when_done {
                s.st.destroy_when_done = false;
                if let Some(go) = s.base.game_object.upgrade() { scene::destroy(&go); }
            }
            continue;
        }
        let Some(go) = s.base.game_object.upgrade() else { continue };
        let pos = go.transform.position();
        let rel = lrot_inv * (pos - lpos);
        let d = rel.length();
        let maxd = s.max_distance.max(1e-4);
        let x = d / maxd;
        let sb = (if s.pan_level_custom_curve.keys.len() > 1 { s.pan_level_custom_curve.evaluate(x) } else { s.spatial_blend() }).clamp(0.0, 1.0);
        let mind = s.min_distance.max(1e-4);
        let rolloff = match s.rolloff_mode {
            AudioRolloffMode::Logarithmic => mind / d.clamp(mind, maxd.max(mind)),
            AudioRolloffMode::Linear => {
                if d <= mind { 1.0 } else { ((maxd - d) / (maxd - mind).max(1e-6)).clamp(0.0, 1.0) }
            }
            AudioRolloffMode::Custom => s.rolloff_custom_curve.evaluate(x).max(0.0),
        };
        let spread = (if s.spread_custom_curve.keys.len() > 1 { s.spread_custom_curve.evaluate(x) } else { s.spread_custom_curve.constant_value() }) * 360.0;
        let mut pan3 = if d > 1e-5 { rel.x / d } else { 0.0 };
        pan3 *= 1.0 - spread.clamp(0.0, 360.0) / 180.0;
        // Constant power (gl^2 + gr^2 = 2), 1 at the centre, capped at 1, exactly 0 at the far side.
        let pan3 = pan3.clamp(-1.0, 1.0);
        let (g3l, g3r) = (libm::sqrtf(1.0 - pan3).min(1.0), libm::sqrtf(1.0 + pan3).min(1.0));
        let p = s.pan_stereo.clamp(-1.0, 1.0);
        let (pl, pr) = ((1.0 - p).min(1.0), (1.0 + p).min(1.0));
        let stereo = s.st.main.as_ref().map(|v| v.clip.channels == 2).unwrap_or_else(|| s.st.one_shots.first().map(|v| v.clip.channels == 2).unwrap_or(false));
        // outL = m0 * l + m1 * r, outR = m2 * l + m3 * r (mono clips feed l = r).
        let m2d = if stereo { [pl, 0.0, 0.0, pr] } else { [pl, 0.0, pr, 0.0] };
        let half = if stereo { 0.5 } else { 1.0 };
        let m3d = if stereo { [g3l * half, g3l * half, g3r * half, g3r * half] } else { [g3l, 0.0, g3r, 0.0] };
        let vol = (if s.mute { 0.0 } else { s.volume.clamp(0.0, 1.0) }) * (if s.ignore_listener_volume { 1.0 } else { volume });
        let mut mat = [0.0; 4];
        for i in 0..4 { mat[i] = vol * ((1.0 - sb) * m2d[i] + sb * m3d[i] * rolloff) / 32768.0; }
        s.st.mat = mat;
        if s.st.fresh { s.st.prev_mat = mat; s.st.fresh = false; }
        s.st.audibility = mat.iter().map(|v| v.abs()).sum::<f32>() * 32768.0;
        let rzm = if s.reverb_zone_mix_custom_curve.keys.len() > 1 { s.reverb_zone_mix_custom_curve.evaluate(x) } else { s.reverb_zone_mix() };
        s.st.send = if s.bypass_reverb_zones || s.bypass_effects { 0.0 } else { rzm * zone_w };
        s.st.bus = if s.bypass_listener_effects || s.bypass_effects { Bus::Bypass } else { Bus::Main };
        s.st.group = s.output_audio_mixer_group.clone();
        let gp = s.st.group.as_ref().map(|g| g.audio_mixer.group_pitch(g.index)).unwrap_or(1.0);
        s.st.rate_mul = s.pitch.clamp(-3.0, 3.0) * gp;
        s.st.lowpass = None;
        if !s.bypass_effects {
            if let Some(f) = go.get_component::<AudioLowPassFilter>() {
                let is_listener = lis.as_ref().map(|l| Gc::ptr_eq(&l.base.game_object(), &go)).unwrap_or(false);
                if f.base.enabled && !is_listener { s.st.lowpass = Some((f.cutoff_frequency, f.lowpass_resonance_q)); }
            }
        }
        s.st.listener_paused = pause && !s.ignore_listener_pause;
        if let Some(g) = &s.st.group { register_mixer(&g.audio_mixer); }
        keep.push(w.clone());
    }
    with(|st| {
        // Keep sources registered while this ran (play() from inside update cannot happen, but be safe).
        let extra: Vec<_> = st.sources.drain(sources.len().min(st.sources.len())..).collect();
        st.sources = keep;
        st.sources.extend(extra);
        st.lis_lowpass = lis_lowpass;
        st.lis_reverb = lis_reverb;
        st.zone = zone.map(|z| z.0);
    });
}

/// Mix into the host buffer: one u32 per frame, left in the low 16 bits.
pub fn mix(out: &mut [u32]) {
    for chunk in out.chunks_mut(BLOCK) { mix_block(chunk); }
}

fn mix_block(out: &mut [u32]) {
    let n = out.len();
    let (sources, mixers, real_limit, dsp) = with(|st| {
        for b in [&mut st.main, &mut st.bypass, &mut st.voice] { b.clear(); b.resize(n * 2, 0.0); }
        st.send.clear();
        st.send.resize(n, 0.0);
        (st.sources.clone(), st.mixers.clone(), st.real_voices, st.dsp)
    });
    let mixers: Vec<Gc<AudioMixer>> = mixers.iter().filter_map(|m| m.upgrade()).collect();
    for m in &mixers {
        for g in m.m().groups.iter_mut() { g.bus.clear(); g.bus.resize(n * 2, 0.0); g.used = false; }
    }
    // Rank: priority, then audibility.
    let mut live: Vec<Gc<AudioSource>> = sources.iter().filter_map(|w| w.upgrade()).filter(|s| s.st.main.is_some() || !s.st.one_shots.is_empty()).collect();
    live.sort_by(|a, b| a.priority.cmp(&b.priority).then(b.st.audibility.partial_cmp(&a.st.audibility).unwrap_or(core::cmp::Ordering::Equal)));
    let mut voice = with(|st| std::mem::take(&mut st.voice));
    let mut ranked = 0;
    let (mut nreal, mut nvirt) = (0, 0);
    for src in &live {
        let s = src.m();
        if s.st.listener_paused { continue; }
        let audible = s.st.audibility > 1e-6 || s.st.prev_mat.iter().any(|v| *v != 0.0);
        let real = audible && ranked < real_limit;
        if audible { ranked += 1; }
        s.st.is_virtual = !real;
        if real { nreal += 1 } else { nvirt += 1 }
        for v in voice.iter_mut() { *v = 0.0; }
        let (m0, m1) = (s.st.prev_mat, s.st.mat);
        let rate = s.st.rate_mul;
        let looping = s.loop_;
        if !s.st.paused {
            if let Some(v) = &mut s.st.main {
                let alive = run_voice(v, rate, looping, if real { Some((&mut voice[..], m0, m1)) } else { None }, n, dsp);
                if !alive {
                    s.st.main = None;
                    s.st.start_frame = 0;
                }
            }
        }
        let mut k = 0;
        while k < s.st.one_shots.len() {
            let v = &mut s.st.one_shots[k];
            let sc = v.vol_scale;
            let (a, b) = (m0.map(|x| x * sc), m1.map(|x| x * sc));
            if run_voice(v, rate, false, if real { Some((&mut voice[..], a, b)) } else { None }, n, dsp) { k += 1; } else { s.st.one_shots.remove(k); }
        }
        s.st.prev_mat = s.st.mat;
        if !real { continue; }
        if let Some((c, q)) = s.st.lowpass {
            s.st.lp.set(c, q);
            s.st.lp.process(&mut voice);
        }
        if let Some(cap) = &mut s.st.capture {
            for f in 0..n {
                cap.buf[cap.pos * 2] = voice[f * 2];
                cap.buf[cap.pos * 2 + 1] = voice[f * 2 + 1];
                cap.pos = (cap.pos + 1) % CAPTURE_FRAMES;
            }
        }
        let send = s.st.send;
        let group = s.st.group.clone();
        let bus = s.st.bus;
        with(|st| {
            if send > 0.0 {
                for f in 0..n { st.send[f] += (voice[f * 2] + voice[f * 2 + 1]) * 0.5 * send; }
            }
            match &group {
                Some(g) => {
                    let gd = &mut g.audio_mixer.m().groups[g.index];
                    gd.used = true;
                    for (o, v) in gd.bus.iter_mut().zip(voice.iter()) { *o += *v; }
                }
                None => {
                    let dst = if bus == Bus::Main { &mut st.main } else { &mut st.bypass };
                    for (o, v) in dst.iter_mut().zip(voice.iter()) { *o += *v; }
                }
            }
        });
    }
    // Mixer groups: children before parents (groups are stored depth first), root into the main bus.
    for m in &mixers {
        let mm = m.m();
        // Always processed (also when no source plays into it) so echo/reverb tails ring out.
        for g in (0..mm.groups.len()).rev() {
            mm.process_group(g);
            let bus = std::mem::take(&mut mm.groups[g].bus);
            match mm.groups[g].parent {
                Some(p) => { for (o, v) in mm.groups[p].bus.iter_mut().zip(bus.iter()) { *o += *v; } }
                None => with(|st| { for (o, v) in st.main.iter_mut().zip(bus.iter()) { *o += *v; } }),
            }
            mm.groups[g].bus = bus;
        }
    }
    with(|st| {
        st.voice = voice;
        st.pub_real = nreal;
        st.pub_virtual = nvirt;
        let st = &mut *st;
        if let Some((c, q)) = st.lis_lowpass {
            st.lis_lp.set(c, q);
            st.lis_lp.process(&mut st.main);
        } else {
            st.lis_lp.reset();
        }
        if let Some(p) = st.lis_reverb {
            st.lis_rev.set(&p);
            st.lis_rev.process_insert(&mut st.main, &mut st.scratch);
        }
        if let Some(p) = st.zone {
            st.zone_rev.set(&p);
            st.zone_rev.process_send(&st.send, &mut st.main);
        }
        for f in 0..n {
            let l = ((st.main[f * 2] + st.bypass[f * 2]) * 32768.0).clamp(-32768.0, 32767.0) as i32;
            let r = ((st.main[f * 2 + 1] + st.bypass[f * 2 + 1]) * 32768.0).clamp(-32768.0, 32767.0) as i32;
            out[f] = (l as u16 as u32) | ((r as u16 as u32) << 16);
        }
        st.dsp += n as u64;
    });
}

/// Run one voice for `n` output frames. With `out`, mixes into it through the gain matrix ramping from
/// m0 to m1 (pre-scaled by 1/32768); without, only advances (virtual). Returns false when it ended.
fn run_voice(v: &mut Voice, rate: f32, looping: bool, out: Option<(&mut [f32], [f32; 4], [f32; 4])>, n: usize, dsp: u64) -> bool {
    let clip = v.clip.clone();
    let c = clip.m();
    let frames = c.samples as i64;
    if frames == 0 { return false; }
    let ch = c.channels as usize;
    let step = (rate as f64 * c.frequency as f64 / OUTPUT_RATE as f64 * FIX) as i64;
    let mut i = 0usize;
    if v.delay > 0 {
        let d = v.delay.min(n as u64);
        v.delay -= d;
        i = d as usize;
    }
    let mut n_end = n;
    if let Some(e) = v.end_at {
        if dsp + n as u64 > e { n_end = e.saturating_sub(dsp) as usize; }
    }
    let (mut buf, m0, dm) = match out {
        Some((b, a, z)) => {
            let inv = 1.0 / n as f32;
            (Some(b), a, [(z[0] - a[0]) * inv, (z[1] - a[1]) * inv, (z[2] - a[2]) * inv, (z[3] - a[3]) * inv])
        }
        None => (None, [0.0; 4], [0.0; 4]),
    };
    let lim = frames << 32;
    let mut guard = 0;
    while i < n_end {
        guard += 1;
        if guard > 64 { break; } // degenerate (e.g. window cannot be filled); try again next block
        if v.pos < 0 || v.pos >= lim {
            if looping { v.pos = v.pos.rem_euclid(lim); continue; }
            return false;
        }
        if step == 0 { return true; }
        let rem = (n_end - i) as i64;
        let mut k = (if step > 0 { (lim - v.pos + step - 1) / step } else { v.pos / (-step) + 1 }).clamp(1, rem);
        let Some(buf) = buf.as_deref_mut() else {
            v.pos += step * k;
            i += k as usize;
            continue;
        };
        let f = v.pos >> 32;
        let last = (v.pos + step * (k - 1)) >> 32;
        let (lo, hi) = if step > 0 { (f, last + 2) } else { (last, f + 2) };
        let (data, ws): (&[i16], i64) = match &c.data {
            ClipData::Pcm(d) => (&d[..], 0),
            ClipData::Stream(info) => {
                let w = v.reader.get_or_insert_with(|| Box::new(StreamWindow::new(info.clone())));
                w.ensure(lo.max(0) as u64, hi.max(0) as u64, step < 0);
                (&w.buf[..], w.start as i64)
            }
            ClipData::Unloaded => return false,
        };
        let wlen = (data.len() / ch) as i64;
        if f < ws || f >= ws + wlen {
            // A streamed window that starts a little AFTER the read position (forward play): skip to its start
            // instead of ending the voice. Seen in Cemu only (2026-11-29, juice/NOTES.md "Look vs the PC
            // original"): in some builds every streamed clip's first window came back as [2, 576) for frame 0,
            // deterministically for that build (a fresh decode gave the same window), so the music and Mrs.
            // Slitherss' quiz clip ended at once and the quiz (and her lasers) never came. The same wasm gives
            // [0, ..) on PC every time. Skipping the missing frames (2 = 45 us here) keeps the voice playing.
            if matches!(c.data, ClipData::Stream(_)) && step > 0 && f >= 0 && f < ws && ws - f <= 4096 && ws < frames && wlen > 0 {
                if v.stream_misses < 1 {
                    crate::warn!("audio: stream '{}' window {}+{} starts after frame {}: skipped to it (Cemu window bug)", c.name, ws, wlen, f);
                }
                v.stream_misses = v.stream_misses.saturating_add(1);
                v.pos = ws << 32;
                continue;
            }
            // Nothing decodable here (truncated stream): treat as the clip end.
            if looping { v.pos = if step > 0 { 0 } else { lim - 1 }; continue; }
            return false;
        }
        // Stay inside the window.
        let kmax = if step > 0 { (((ws + wlen) << 32) - v.pos - 1) / step + 1 } else { (v.pos - (ws << 32)) / (-step) + 1 };
        k = k.min(kmax).max(1);
        let mut p = v.pos;
        let mut o = i * 2;
        let wl = wlen as usize;
        let mut m = [m0[0] + dm[0] * i as f32, m0[1] + dm[1] * i as f32, m0[2] + dm[2] * i as f32, m0[3] + dm[3] * i as f32];
        const INV: f32 = 1.0 / 4294967296.0;
        if ch == 2 {
            for _ in 0..k {
                let fi = ((p >> 32) - ws) as usize;
                let fr = (p as u64 & 0xffff_ffff) as f32 * INV;
                let f1 = if fi + 1 < wl { fi + 1 } else { fi };
                let (l0, r0) = (data[fi * 2] as f32, data[fi * 2 + 1] as f32);
                let l = l0 + (data[f1 * 2] as f32 - l0) * fr;
                let r = r0 + (data[f1 * 2 + 1] as f32 - r0) * fr;
                buf[o] += m[0] * l + m[1] * r;
                buf[o + 1] += m[2] * l + m[3] * r;
                for j in 0..4 { m[j] += dm[j]; }
                o += 2;
                p += step;
            }
        } else {
            for _ in 0..k {
                let fi = ((p >> 32) - ws) as usize;
                let fr = (p as u64 & 0xffff_ffff) as f32 * INV;
                let f1 = if fi + 1 < wl { fi + 1 } else { fi };
                let s0 = data[fi] as f32;
                let x = s0 + (data[f1] as f32 - s0) * fr;
                buf[o] += (m[0] + m[1]) * x;
                buf[o + 1] += (m[2] + m[3]) * x;
                for j in 0..4 { m[j] += dm[j]; }
                o += 2;
                p += step;
            }
        }
        v.pos = p;
        i += k as usize;
        guard = 0;
    }
    if n_end < n { return false; }
    true
}
