//! Small, cheap DSP blocks for the mixer: resonant low-pass (AudioLowPassFilter), an I3DL2-ish reverb
//! (AudioReverbFilter / AudioReverbZone / mixer "SFX Reverb"), echo (mixer "Echo"), and the FFT behind
//! AudioSource.GetSpectrumData. All f32, stereo interleaved buffers.

use std::f32::consts::PI;

pub const RATE: f32 = 48000.0;

/// RBJ biquad low-pass, stereo.
#[derive(Clone, Default)]
pub struct LowPass {
    b0: f32,
    b1: f32,
    b2: f32,
    a1: f32,
    a2: f32,
    z: [[f32; 2]; 2],
    cutoff: f32,
    q: f32,
}

impl LowPass {
    pub fn set(&mut self, cutoff: f32, q: f32) {
        let cutoff = cutoff.clamp(10.0, 22000.0);
        let q = q.clamp(0.5, 10.0);
        if cutoff == self.cutoff && q == self.q { return; }
        self.cutoff = cutoff;
        self.q = q;
        let w = 2.0 * PI * cutoff.min(RATE * 0.49) / RATE;
        let (sn, cs) = (libm::sinf(w), libm::cosf(w));
        let alpha = sn / (2.0 * q);
        let a0 = 1.0 + alpha;
        self.b0 = (1.0 - cs) / 2.0 / a0;
        self.b1 = (1.0 - cs) / a0;
        self.b2 = self.b0;
        self.a1 = -2.0 * cs / a0;
        self.a2 = (1.0 - alpha) / a0;
    }
    pub fn reset(&mut self) { self.z = [[0.0; 2]; 2]; }
    /// Transposed direct form II over a stereo buffer.
    pub fn process(&mut self, buf: &mut [f32]) {
        let (b0, b1, b2, a1, a2) = (self.b0, self.b1, self.b2, self.a1, self.a2);
        for c in 0..2 {
            let [mut z1, mut z2] = self.z[c];
            let mut i = c;
            while i < buf.len() {
                let x = buf[i];
                let y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
                buf[i] = y;
                i += 2;
            }
            // Flush denormals (the Wii U FPU is slow on them).
            if z1.abs() < 1e-20 { z1 = 0.0; }
            if z2.abs() < 1e-20 { z2 = 0.0; }
            self.z[c] = [z1, z2];
        }
    }
}

/// Reverb parameters in Unity/I3DL2 units (levels in millibels).
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct ReverbParams {
    pub dry_level: f32,
    pub room: f32,
    pub room_hf: f32,
    pub room_lf: f32,
    pub decay_time: f32,
    pub decay_hf_ratio: f32,
    pub reflections_level: f32,
    pub reflections_delay: f32,
    pub reverb_level: f32,
    pub reverb_delay: f32,
    pub hf_reference: f32,
    pub lf_reference: f32,
    pub diffusion: f32,
    pub density: f32,
}

impl Default for ReverbParams {
    /// Unity's AudioReverbFilter defaults (preset User / Generic-like).
    fn default() -> Self {
        ReverbParams {
            dry_level: 0.0,
            room: 0.0,
            room_hf: 0.0,
            room_lf: 0.0,
            decay_time: 1.0,
            decay_hf_ratio: 0.5,
            reflections_level: -10000.0,
            reflections_delay: 0.0,
            reverb_level: 0.0,
            reverb_delay: 0.04,
            hf_reference: 5000.0,
            lf_reference: 250.0,
            diffusion: 100.0,
            density: 100.0,
        }
    }
}

pub fn mb_to_gain(mb: f32) -> f32 { if mb <= -9999.0 { 0.0 } else { libm::powf(10.0, mb / 2000.0) } }
pub fn db_to_gain(db: f32) -> f32 { if db <= -80.0 { 0.0 } else { libm::powf(10.0, db / 20.0) } }

/// AudioReverbPreset (Unity enum order) -> I3DL2 values (FMOD's preset table).
pub fn reverb_preset(p: i32) -> Option<ReverbParams> {
    // room, roomHF, roomLF, decay, hfRatio, reflections, reflDelay, reverb, revDelay, diffusion, density
    let t: [f32; 11] = match p {
        0 => return Some(ReverbParams { room: -10000.0, ..Default::default() }), // Off
        1 => [-1000., -100., 0., 1.49, 0.83, -2602., 0.007, 200., 0.011, 100., 100.], // Generic
        2 => [-1000., -6000., 0., 0.17, 0.10, -1204., 0.001, 207., 0.002, 100., 100.], // PaddedCell
        3 => [-1000., -454., 0., 0.40, 0.83, -1646., 0.002, 53., 0.003, 100., 100.], // Room
        4 => [-1000., -1200., 0., 1.49, 0.54, -370., 0.007, 1030., 0.011, 100., 60.], // Bathroom
        5 => [-1000., -6000., 0., 0.50, 0.10, -1376., 0.003, -1104., 0.004, 100., 100.], // Livingroom
        6 => [-1000., -300., 0., 2.31, 0.64, -711., 0.012, 83., 0.017, 100., 100.], // Stoneroom
        7 => [-1000., -476., 0., 4.32, 0.59, -789., 0.020, -289., 0.030, 100., 100.], // Auditorium
        8 => [-1000., -500., 0., 3.92, 0.70, -1230., 0.020, -2., 0.029, 100., 100.], // Concerthall
        9 => [-1000., 0., 0., 2.91, 1.30, -602., 0.015, -302., 0.022, 100., 100.], // Cave
        10 => [-1000., -698., 0., 7.24, 0.33, -1166., 0.020, 16., 0.030, 100., 100.], // Arena
        11 => [-1000., -1000., 0., 10.05, 0.23, -602., 0.020, 198., 0.030, 100., 100.], // Hangar
        12 => [-1000., -4000., 0., 0.30, 0.10, -1831., 0.002, -1630., 0.030, 100., 100.], // CarpettedHallway
        13 => [-1000., -300., 0., 1.49, 0.59, -1219., 0.007, 441., 0.011, 100., 100.], // Hallway
        14 => [-1000., -237., 0., 2.70, 0.79, -1214., 0.013, 395., 0.020, 100., 100.], // StoneCorridor
        15 => [-1000., -270., 0., 1.49, 0.86, -1204., 0.007, -4., 0.011, 30., 100.], // Alley
        16 => [-1000., -3300., 0., 1.49, 0.54, -2560., 0.162, -229., 0.088, 79., 100.], // Forest
        17 => [-1000., -800., 0., 1.49, 0.67, -2273., 0.007, -1691., 0.011, 50., 100.], // City
        18 => [-1000., -2500., 0., 1.49, 0.21, -2780., 0.300, -1434., 0.100, 27., 100.], // Mountains
        19 => [-1000., -1000., 0., 1.49, 0.83, -10000., 0.061, 500., 0.025, 100., 100.], // Quarry
        20 => [-1000., -2000., 0., 1.49, 0.50, -2466., 0.179, -1926., 0.100, 21., 100.], // Plain
        21 => [-1000., 0., 0., 1.65, 1.50, -1363., 0.008, -1153., 0.012, 100., 100.], // ParkingLot
        22 => [-1000., -1000., 0., 2.81, 0.14, 429., 0.014, 1023., 0.021, 80., 60.], // SewerPipe
        23 => [-1000., -4000., 0., 1.49, 0.10, -449., 0.007, 1700., 0.011, 100., 100.], // Underwater
        24 => [-1000., 0., 0., 8.39, 1.39, -115., 0.002, 985., 0.030, 100., 100.], // Drugged
        25 => [-1000., -400., 0., 17.23, 0.56, -1713., 0.020, -613., 0.030, 100., 100.], // Dizzy
        26 => [-1000., -151., 0., 7.56, 0.91, -626., 0.020, 774., 0.030, 100., 100.], // Psychotic
        _ => return None, // 27 = User: keep the serialized values
    };
    Some(ReverbParams {
        dry_level: 0.0,
        room: t[0],
        room_hf: t[1],
        room_lf: t[2],
        decay_time: t[3],
        decay_hf_ratio: t[4],
        reflections_level: t[5],
        reflections_delay: t[6],
        reverb_level: t[7],
        reverb_delay: t[8],
        diffusion: t[9],
        density: t[10],
        hf_reference: 5000.0,
        lf_reference: 250.0,
    })
}

/// A Freeverb-style reverb (4 combs, 2 all-passes per side) driven by I3DL2 parameters. Not FMOD's
/// SFX Reverb, but decay time, HF damping, levels and pre-delay follow the same numbers.
pub struct Reverb {
    combs: [[Comb; 4]; 2],
    aps: [[AllPass; 2]; 2],
    pre: Vec<f32>,
    pre_pos: usize,
    pre_len: usize,
    early_gain: f32,
    late_gain: f32,
    dry: f32,
    in_lp: f32,
    in_lp_k: f32,
    params: Option<ReverbParams>,
    /// Silent tail length left (frames): processing is skipped once input and tail are both silent.
    tail: u32,
}

struct Comb {
    buf: Vec<f32>,
    pos: usize,
    fb: f32,
    damp: f32,
    lp: f32,
}

impl Comb {
    fn new(len: usize) -> Comb { Comb { buf: vec![0.0; len], pos: 0, fb: 0.0, damp: 0.0, lp: 0.0 } }
    #[inline]
    fn tick(&mut self, x: f32) -> f32 {
        let y = self.buf[self.pos];
        self.lp = y * (1.0 - self.damp) + self.lp * self.damp;
        self.buf[self.pos] = x + self.lp * self.fb;
        self.pos += 1;
        if self.pos == self.buf.len() { self.pos = 0; }
        y
    }
}

struct AllPass {
    buf: Vec<f32>,
    pos: usize,
}

impl AllPass {
    #[inline]
    fn tick(&mut self, x: f32, g: f32) -> f32 {
        let b = self.buf[self.pos];
        let y = b - x;
        self.buf[self.pos] = x + b * g;
        self.pos += 1;
        if self.pos == self.buf.len() { self.pos = 0; }
        y
    }
}

const COMB_LEN: [usize; 4] = [1214, 1293, 1390, 1476]; // Freeverb's tunings at 48 kHz
const AP_LEN: [usize; 2] = [605, 480];
const SPREAD: usize = 25;

impl Default for Reverb {
    fn default() -> Self { Reverb::new() }
}

impl Reverb {
    pub fn new() -> Reverb {
        let mk = |s: usize| [Comb::new(COMB_LEN[0] + s), Comb::new(COMB_LEN[1] + s), Comb::new(COMB_LEN[2] + s), Comb::new(COMB_LEN[3] + s)];
        let ap = |s: usize| [AllPass { buf: vec![0.0; AP_LEN[0] + s], pos: 0 }, AllPass { buf: vec![0.0; AP_LEN[1] + s], pos: 0 }];
        Reverb {
            combs: [mk(0), mk(SPREAD)],
            aps: [ap(0), ap(SPREAD)],
            pre: vec![0.0; 48000 / 5 + 1],
            pre_pos: 0,
            pre_len: 1,
            early_gain: 0.0,
            late_gain: 0.0,
            dry: 1.0,
            in_lp: 0.0,
            in_lp_k: 0.0,
            params: None,
            tail: 0,
        }
    }

    pub fn set(&mut self, p: &ReverbParams) {
        if self.params.as_ref() == Some(p) { return; }
        self.params = Some(*p);
        let room = mb_to_gain(p.room);
        self.dry = mb_to_gain(p.dry_level);
        self.late_gain = room * mb_to_gain(p.reverb_level);
        self.early_gain = room * mb_to_gain(p.reflections_level);
        let decay = p.decay_time.clamp(0.1, 20.0);
        let damp = (1.0 - p.decay_hf_ratio.clamp(0.1, 2.0)).clamp(0.0, 0.7) * 0.7 + 0.05;
        for side in &mut self.combs {
            for c in side.iter_mut() {
                // Gain per round trip for a -60 dB decay in `decay` seconds.
                c.fb = libm::powf(10.0, -3.0 * c.buf.len() as f32 / (decay * RATE)).min(0.98);
                c.damp = damp;
            }
        }
        // Room HF (mB at hf_reference) as a one-pole on the input.
        let hf = mb_to_gain(p.room_hf).clamp(0.01, 1.0);
        self.in_lp_k = if hf >= 0.999 { 0.0 } else { (1.0 - hf).clamp(0.0, 0.95) };
        self.pre_len = ((p.reverb_delay.clamp(0.0, 0.2) * RATE) as usize).clamp(1, self.pre.len());
        self.tail = (decay * RATE) as u32;
    }

    /// Whether the wet path produces anything at all.
    pub fn wet_active(&self) -> bool { self.late_gain > 1e-4 || self.early_gain > 1e-4 }
    pub fn dry_gain(&self) -> f32 { self.dry }

    /// `input` mono wet send (len n), adds the wet stereo signal to `out` (len 2n).
    pub fn process_send(&mut self, input: &[f32], out: &mut [f32]) {
        if !self.wet_active() { return; }
        let silent = input.iter().all(|&x| x.abs() < 1e-6);
        if silent {
            if self.tail == 0 { return; }
            self.tail = self.tail.saturating_sub(input.len() as u32);
        } else if let Some(p) = self.params {
            self.tail = (p.decay_time.clamp(0.1, 20.0) * RATE) as u32;
        }
        let gain_in = 0.06; // Freeverb's fixed input gain for 4 combs
        let (late, early, k) = (self.late_gain, self.early_gain, self.in_lp_k);
        for (i, &x0) in input.iter().enumerate() {
            self.in_lp = x0 + (self.in_lp - x0) * k;
            let x = self.in_lp;
            // Pre-delay line.
            let rd = (self.pre_pos + self.pre.len() - self.pre_len) % self.pre.len();
            let d = self.pre[rd];
            self.pre[self.pre_pos] = x;
            self.pre_pos += 1;
            if self.pre_pos == self.pre.len() { self.pre_pos = 0; }
            let xi = d * gain_in;
            for side in 0..2 {
                let mut acc = 0.0;
                for c in self.combs[side].iter_mut() { acc += c.tick(xi); }
                for a in self.aps[side].iter_mut() { acc = a.tick(acc, 0.5); }
                out[i * 2 + side] += acc * late + x * early * 0.5;
            }
        }
        for side in &mut self.combs {
            for c in side.iter_mut() { if c.lp.abs() < 1e-20 { c.lp = 0.0; } }
        }
        if self.in_lp.abs() < 1e-20 { self.in_lp = 0.0; }
    }

    /// In place on a stereo bus: out = dry * in + wet(in).
    pub fn process_insert(&mut self, buf: &mut [f32], scratch: &mut Vec<f32>) {
        let n = buf.len() / 2;
        scratch.clear();
        scratch.extend((0..n).map(|i| (buf[i * 2] + buf[i * 2 + 1]) * 0.5));
        let dry = self.dry;
        if dry != 1.0 { for v in buf.iter_mut() { *v *= dry; } }
        self.process_send(&scratch[..], buf);
    }
}

/// Unity mixer "Echo": delay (ms), decay (0..1 feedback), dry and wet mix.
pub struct Echo {
    buf: Vec<f32>,
    pos: usize,
    len: usize,
}

impl Default for Echo {
    fn default() -> Self { Echo { buf: Vec::new(), pos: 0, len: 0 } }
}

impl Echo {
    pub fn process(&mut self, io: &mut [f32], delay_ms: f32, decay: f32, dry: f32, wet: f32) {
        let len = ((delay_ms.clamp(1.0, 5000.0) / 1000.0 * RATE) as usize).max(1) * 2;
        if self.len != len {
            self.buf = vec![0.0; len];
            self.len = len;
            self.pos = 0;
        }
        let decay = decay.clamp(0.0, 1.0);
        for v in io.iter_mut() {
            let d = self.buf[self.pos];
            let x = *v;
            self.buf[self.pos] = x + d * decay;
            *v = x * dry + d * wet;
            self.pos += 1;
            if self.pos == len { self.pos = 0; }
        }
    }
}

/// UnityEngine.FFTWindow.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum FftWindow {
    Rectangular,
    #[default]
    Triangle,
    Hamming,
    Hanning,
    Blackman,
    BlackmanHarris,
}

pub fn window(w: FftWindow, i: usize, n: usize) -> f32 {
    let x = i as f32 / (n - 1).max(1) as f32;
    let c = |k: f32| libm::cosf(2.0 * PI * k * x);
    match w {
        FftWindow::Rectangular => 1.0,
        FftWindow::Triangle => 1.0 - (2.0 * x - 1.0).abs(),
        FftWindow::Hamming => 0.54 - 0.46 * c(1.0),
        FftWindow::Hanning => 0.5 - 0.5 * c(1.0),
        FftWindow::Blackman => 0.42 - 0.5 * c(1.0) + 0.08 * c(2.0),
        FftWindow::BlackmanHarris => 0.35875 - 0.48829 * c(1.0) + 0.14128 * c(2.0) - 0.01168 * c(3.0),
    }
}

/// In-place radix-2 complex FFT (n a power of two).
pub fn fft(re: &mut [f32], im: &mut [f32]) {
    let n = re.len();
    debug_assert!(n.is_power_of_two() && im.len() == n);
    let mut j = 0;
    for i in 1..n {
        let mut bit = n >> 1;
        while j & bit != 0 { j ^= bit; bit >>= 1; }
        j |= bit;
        if i < j { re.swap(i, j); im.swap(i, j); }
    }
    let mut len = 2;
    while len <= n {
        let ang = -2.0 * PI / len as f32;
        let (wr, wi) = (libm::cosf(ang), libm::sinf(ang));
        let mut i = 0;
        while i < n {
            let (mut cr, mut ci) = (1.0f32, 0.0f32);
            for k in 0..len / 2 {
                let (a, b) = (i + k, i + k + len / 2);
                let tr = re[b] * cr - im[b] * ci;
                let ti = re[b] * ci + im[b] * cr;
                re[b] = re[a] - tr;
                im[b] = im[a] - ti;
                re[a] += tr;
                im[a] += ti;
                let ncr = cr * wr - ci * wi;
                ci = cr * wi + ci * wr;
                cr = ncr;
            }
            i += len;
        }
        len <<= 1;
    }
}

/// Magnitude spectrum of `samples` (time order, len 2 * out.len()): out[k] = |X[k]| / N after windowing.
/// A full-scale sine reads 0.5 at its bin with the rectangular window (0.25 with the triangle).
pub fn spectrum(samples: &[f32], out: &mut [f32], w: FftWindow) {
    let n = samples.len();
    let mut re: Vec<f32> = samples.iter().enumerate().map(|(i, &s)| s * window(w, i, n)).collect();
    let mut im = vec![0.0; n];
    fft(&mut re, &mut im);
    let inv = 1.0 / n as f32;
    for (k, o) in out.iter_mut().enumerate() {
        *o = libm::sqrtf(re[k] * re[k] + im[k] * im[k]) * inv;
    }
}
