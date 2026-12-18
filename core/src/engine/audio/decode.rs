//! Clip decoding to 16-bit PCM: Ogg Vorbis (lewton's packet decoder over the `ogg` crate's packet reader,
//! with our own page table for exact seeking) and RIFF WAV.
//!
//! Positions: page granules cannot be trusted (some of the game's files, e.g. "Clog Dialog_1", have pages
//! whose granule is 448 frames off while the packets themselves are fine). So when a file is opened, the
//! page scan reads the first two bytes of every packet (Vorbis mode + window flags) and counts each
//! packet's output length exactly like the decoder will (`get_decoded_sample_count`). That gives the
//! true frame position at the start of every page, used for seeking; only the last page's granule is
//! used, to trim the encoder padding at the end.

use lewton::audio::{get_decoded_sample_count, read_audio_packet_generic, PreviousWindowRight};
use lewton::header::{read_header_comment, read_header_ident, read_header_setup, IdentHeader, SetupHeader};
use lewton::samples::InterleavedSamples;
use ogg::PacketReader;
use std::io::{Cursor, SeekFrom};
use std::rc::Rc;

/// One Ogg page: byte offset, decoded frame position at its start, and whether it begins with a new
/// packet (not a continuation), i.e. whether decoding can start there.
#[derive(Clone, Copy)]
struct Page {
    off: u32,
    start: u64,
    fresh: bool,
}

/// A parsed Ogg Vorbis file kept in memory (compressed), shared by every voice that streams it.
pub struct VorbisInfo {
    pub bytes: Rc<[u8]>,
    pub ident: IdentHeader,
    pub setup: SetupHeader,
    pub channels: u32,
    pub rate: u32,
    /// Total frames.
    pub frames: u64,
    pages: Vec<Page>,
    /// First page after the three header packets.
    first_audio_page: usize,
}

impl VorbisInfo {
    pub fn parse(bytes: Rc<[u8]>) -> Result<VorbisInfo, String> {
        let mut rdr = PacketReader::new(Cursor::new(bytes.clone()));
        let mut next = || -> Result<Vec<u8>, String> {
            match rdr.read_packet() {
                Ok(Some(p)) => Ok(p.data),
                Ok(None) => Err("ogg: missing header packet".into()),
                Err(e) => Err(format!("ogg: {e:?}")),
            }
        };
        let ident = read_header_ident(&next()?).map_err(|e| format!("vorbis ident: {e:?}"))?;
        read_header_comment(&next()?).map_err(|e| format!("vorbis comment: {e:?}"))?;
        let setup = read_header_setup(&next()?, ident.audio_channels, (ident.blocksize_0, ident.blocksize_1))
            .map_err(|e| format!("vorbis setup: {e:?}"))?;
        let (pages, first_audio_page, counted, last_granule) = scan_pages(&bytes, &ident, &setup);
        // The last granule trims the final packet's padding (when it is plausible).
        let frames = if last_granule <= counted && counted - last_granule < 8192 { last_granule } else { counted };
        if ident.audio_channels == 0 || ident.audio_channels > 2 {
            return Err(format!("vorbis: {} channels not supported", ident.audio_channels));
        }
        Ok(VorbisInfo {
            channels: ident.audio_channels as u32,
            rate: ident.audio_sample_rate,
            bytes,
            ident,
            setup,
            frames,
            pages,
            first_audio_page,
        })
    }

    /// Decode the whole stream (DecompressOnLoad).
    pub fn decode_all(self: &Rc<Self>) -> Vec<i16> {
        let ch = self.channels as usize;
        let mut out = Vec::with_capacity(self.frames as usize * ch);
        let mut s = VorbisStream::new(self.clone());
        while s.next_packet(&mut out).is_some() {}
        out.truncate(self.frames as usize * ch);
        out
    }
}

/// Walk every Ogg page (headers, lacing tables and the first two bytes of each packet only).
/// Returns (pages, first audio page, total counted frames, last page granule).
fn scan_pages(b: &[u8], ident: &IdentHeader, setup: &SetupHeader) -> (Vec<Page>, usize, u64, u64) {
    let mut pages = Vec::new();
    let mut o = 0usize;
    let mut packets = 0u32; // completed packets (the first three are headers)
    let mut pos = 0u64;
    let mut first_audio_page = usize::MAX;
    let mut in_pkt = false;
    let mut head = [0u8; 2];
    let mut have = 0usize;
    let mut len = 0usize;
    let mut last_granule = 0u64;
    while o + 27 <= b.len() {
        if &b[o..o + 4] != b"OggS" {
            // Lost sync (garbage): look for the next capture pattern.
            match b[o + 1..].windows(4).position(|w| w == b"OggS") {
                Some(p) => { o += 1 + p; in_pkt = false; continue; }
                None => break,
            }
        }
        let nseg = b[o + 26] as usize;
        if o + 27 + nseg > b.len() { break; }
        let lacing = &b[o + 27..o + 27 + nseg];
        let body_len: usize = lacing.iter().map(|&x| x as usize).sum();
        let g = u64::from_le_bytes(b[o + 6..o + 14].try_into().unwrap());
        if g != u64::MAX { last_granule = g; }
        let continued = b[o + 5] & 1 != 0;
        if !continued { in_pkt = false; }
        if packets >= 3 && first_audio_page == usize::MAX && !in_pkt { first_audio_page = pages.len(); }
        pages.push(Page { off: o as u32, start: pos, fresh: !in_pkt });
        let mut so = o + 27 + nseg;
        for &l in lacing {
            let l = l as usize;
            if !in_pkt { in_pkt = true; have = 0; len = 0; }
            while have < 2 && have < len + l {
                let k = have - len;
                if so + k >= b.len() { break; }
                head[have] = b[so + k];
                have += 1;
            }
            len += l;
            so += l;
            if l < 255 {
                in_pkt = false;
                packets += 1;
                if packets > 3 && len > 0 {
                    let n = get_decoded_sample_count(ident, setup, &head[..have]).unwrap_or(0) as u64;
                    // The first audio packet only primes the overlap: no output.
                    if packets > 4 { pos += n; }
                }
            }
        }
        o += 27 + nseg + body_len;
    }
    if first_audio_page == usize::MAX { first_audio_page = pages.len(); }
    (pages, first_audio_page, pos, last_granule)
}

/// A sequential Vorbis decoder with exact frame positions and seeking.
pub struct VorbisStream {
    info: Rc<VorbisInfo>,
    rdr: PacketReader<Cursor<Rc<[u8]>>>,
    pwr: PreviousWindowRight,
    /// Frame index of the next sample produced.
    pos: u64,
    /// The next packet only primes the overlap (fresh `pwr`) and produces nothing: Some(false) at the
    /// stream start (position stays 0), Some(true) after a seek (position advances by its length).
    priming: Option<bool>,
    pub eof: bool,
}

impl VorbisStream {
    pub fn new(info: Rc<VorbisInfo>) -> VorbisStream {
        let rdr = PacketReader::new(Cursor::new(info.bytes.clone()));
        let mut s = VorbisStream { info, rdr, pwr: PreviousWindowRight::new(), pos: 0, priming: None, eof: false };
        s.restart();
        s
    }

    pub fn info(&self) -> &Rc<VorbisInfo> { &self.info }

    fn restart(&mut self) {
        let fa = self.info.first_audio_page;
        let off = self.info.pages.get(fa).map(|p| p.off as u64).unwrap_or(self.info.bytes.len() as u64);
        let _ = self.rdr.seek_bytes(SeekFrom::Start(off));
        self.pwr = PreviousWindowRight::new();
        self.pos = 0;
        self.priming = Some(false);
        self.eof = false;
    }

    /// Position the decoder so the next samples produced start at or before frame `f`.
    pub fn seek(&mut self, f: u64) {
        let pages = &self.info.pages;
        let fa = self.info.first_audio_page;
        // The page to start from: a fresh one whose start is <= f, one more back so that the priming
        // packet (which produces nothing) cannot swallow f.
        let (mut last, mut prev) = (None, None);
        for (i, p) in pages.iter().enumerate().skip(fa + 1) {
            if p.start > f { break; }
            if p.fresh {
                prev = last;
                last = Some(i);
            }
        }
        match prev {
            Some(i) => {
                let p = pages[i];
                let _ = self.rdr.seek_bytes(SeekFrom::Start(p.off as u64));
                self.pwr = PreviousWindowRight::new();
                self.pos = p.start;
                self.priming = Some(true);
                self.eof = false;
            }
            None => self.restart(),
        }
    }

    /// Decode the next audio packet, appending interleaved i16 to `out`. Returns the frame index of the
    /// first appended frame (packets that produce nothing are skipped), or None at the end of the stream.
    pub fn next_packet(&mut self, out: &mut Vec<i16>) -> Option<u64> {
        let ch = self.info.channels as usize;
        let frames = self.info.frames;
        loop {
            if self.pos >= frames { self.eof = true; return None; }
            let pkt = match self.rdr.read_packet() {
                Ok(Some(p)) => p,
                _ => { self.eof = true; return None; }
            };
            if pkt.data.is_empty() { continue; } // zero-length packets carry nothing
            let count = get_decoded_sample_count(&self.info.ident, &self.info.setup, &pkt.data).unwrap_or(0);
            let res: Result<InterleavedSamples<i16>, _> = read_audio_packet_generic(&self.info.ident, &self.info.setup, &pkt.data, &mut self.pwr);
            if let Some(advance) = self.priming.take() {
                if advance { self.pos += count as u64; }
                continue;
            }
            let start = self.pos;
            let mark = out.len();
            // A corrupt packet (or the one after it, which only re-primes the overlap) becomes silence of
            // its length, so every later position stays exact.
            match res {
                Ok(d) => {
                    out.extend_from_slice(&d.samples);
                    out.resize(mark + count * ch, 0);
                }
                Err(_) => {
                    self.pwr = PreviousWindowRight::new();
                    out.resize(mark + count * ch, 0);
                }
            }
            self.pos += count as u64;
            // The end: drop the encoder's padding.
            if self.pos > frames {
                out.truncate(mark + (frames - start) as usize * ch);
                self.pos = frames;
            }
            if pkt.last_in_stream() { self.eof = true; }
            if out.len() > mark { return Some(start); }
            if self.eof { return None; }
        }
    }
}

/// A decoded window over a streamed clip: `buf` holds frames [start, start + len) interleaved.
pub struct StreamWindow {
    dec: VorbisStream,
    pub buf: Vec<i16>,
    pub start: u64,
}

/// Frames kept behind the read position (for interpolation and short backward steps).
const KEEP_BEHIND: u64 = 64;

impl StreamWindow {
    pub fn new(info: Rc<VorbisInfo>) -> StreamWindow {
        StreamWindow { dec: VorbisStream::new(info), buf: Vec::new(), start: 0 }
    }

    pub fn end(&self) -> u64 { self.start + (self.buf.len() / self.dec.info.channels as usize) as u64 }

    /// Make the window cover [lo, hi) (clipped to the clip). `reverse`: playing backwards, so a seek lands
    /// half a second before `lo` to serve the following blocks from the same decode.
    pub fn ensure(&mut self, lo: u64, hi: u64, reverse: bool) {
        let info = self.dec.info.clone();
        let ch = info.channels as usize;
        let hi = hi.min(info.frames);
        let lo = lo.min(hi);
        let end = self.end();
        let far_ahead = lo > end + info.rate as u64; // skipping more than a second: seek instead of decode
        if lo < self.start || far_ahead || (self.buf.is_empty() && lo != self.start) {
            let target = if reverse { lo.saturating_sub(info.rate as u64 / 2) } else { lo };
            self.dec.seek(target);
            self.buf.clear();
            self.start = target;
            // Decode until the first packet covering `target`, dropping what lies before it.
            while !self.dec.eof {
                let Some(s) = self.dec.next_packet(&mut self.buf) else { break };
                let n = (self.buf.len() / ch) as u64;
                self.start = s;
                if s + n <= target {
                    self.buf.clear();
                    continue;
                }
                if s < target {
                    let drop = (target - s) as usize * ch;
                    self.buf.drain(..drop);
                    self.start = target;
                }
                break;
            }
        } else if lo > self.start + KEEP_BEHIND && !reverse {
            // Forward: drop consumed frames.
            let drop = ((lo - KEEP_BEHIND - self.start) as usize * ch).min(self.buf.len());
            if drop >= 8192 {
                self.buf.drain(..drop);
                self.start += (drop / ch) as u64;
            }
        }
        while self.end() < hi && !self.dec.eof {
            let mark = self.buf.len();
            let expect = self.end();
            let Some(s) = self.dec.next_packet(&mut self.buf) else { break };
            if s != expect {
                // A gap (corrupt data): restart the window at the new packet.
                self.buf.drain(..mark);
                self.start = s;
            }
        }
        // Reverse playback never consumes the top: cap the window at a few seconds.
        let max = info.rate as usize * 6 * ch;
        if reverse && self.buf.len() > max {
            let keep_hi = ((hi.max(self.start) - self.start) as usize * ch).min(self.buf.len());
            self.buf.truncate(keep_hi.max(max / 2));
        }
    }
}

/// RIFF WAV (PCM 8/16/24/32-bit, float 32, extensible) -> (channels, rate, interleaved i16). More than two
/// channels keep the first two.
pub fn parse_wav(b: &[u8]) -> Result<(u32, u32, Vec<i16>), String> {
    if b.len() < 12 || &b[0..4] != b"RIFF" || &b[8..12] != b"WAVE" { return Err("not a RIFF WAVE file".into()); }
    let rd16 = |o: usize| u16::from_le_bytes([b[o], b[o + 1]]);
    let rd32 = |o: usize| u32::from_le_bytes([b[o], b[o + 1], b[o + 2], b[o + 3]]);
    let mut o = 12;
    let mut fmt: Option<(u16, u16, u32, u16)> = None;
    while o + 8 <= b.len() {
        let id = &b[o..o + 4];
        let len = rd32(o + 4) as usize;
        let body = o + 8;
        let body_end = (body + len).min(b.len());
        if id == b"fmt " && len >= 16 {
            let mut tag = rd16(body);
            if tag == 0xFFFE && len >= 26 { tag = rd16(body + 24); }
            fmt = Some((tag, rd16(body + 2), rd32(body + 4), rd16(body + 14)));
        } else if id == b"data" {
            let (tag, ch, rate, bits) = fmt.ok_or("wav: data before fmt")?;
            let ch_in = ch.max(1) as usize;
            let ch_out = ch_in.min(2);
            let bps = (bits as usize).div_ceil(8);
            if bps == 0 { return Err("wav: 0 bits".into()); }
            let data = &b[body..body_end];
            let frames = data.len() / (bps * ch_in);
            let mut out = Vec::with_capacity(frames * ch_out);
            for f in 0..frames {
                for c in 0..ch_out {
                    let p = (f * ch_in + c) * bps;
                    let s = &data[p..p + bps];
                    let v: i16 = match (tag, bps) {
                        (1, 1) => ((s[0] as i16) - 128) << 8,
                        (1, 2) => i16::from_le_bytes([s[0], s[1]]),
                        (1, 3) => i16::from_le_bytes([s[1], s[2]]),
                        (1, 4) => i16::from_le_bytes([s[2], s[3]]),
                        (3, 4) => {
                            let x = f32::from_le_bytes([s[0], s[1], s[2], s[3]]);
                            (x.clamp(-1.0, 1.0) * 32767.0) as i16
                        }
                        _ => return Err(format!("wav: format {tag} with {bits} bits not supported")),
                    };
                    out.push(v);
                }
            }
            return Ok((ch_out as u32, rate, out));
        }
        o = body + len + (len & 1);
    }
    Err("wav: no data chunk".into())
}
