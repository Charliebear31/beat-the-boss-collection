//! Unity YAML: split a file into documents ("--- !u!<class> &<fileID>") and parse each body into a small
//! tree with yaml-rust2's event parser. Scalars keep their text and whether they were plain (unquoted), so
//! the value encoder decides what is a number.

use yaml_rust2::parser::{Event, MarkedEventReceiver, Parser};
use yaml_rust2::scanner::{Marker, TScalarStyle};

#[derive(Debug, Clone)]
pub enum Y {
    /// text, plain (unquoted)
    S(String, bool),
    M(Vec<(String, Y)>),
    L(Vec<Y>),
}

impl Y {
    pub fn get(&self, k: &str) -> Option<&Y> {
        match self {
            Y::M(v) => v.iter().find(|(a, _)| a == k).map(|(_, b)| b),
            _ => None,
        }
    }
    pub fn text(&self) -> &str {
        match self {
            Y::S(s, _) => s,
            _ => "",
        }
    }
    pub fn f(&self, k: &str) -> f32 { self.get(k).map(|v| parse_f(v.text())).unwrap_or(0.0) }
    pub fn i(&self, k: &str) -> i64 { self.get(k).map(|v| v.text().trim().parse::<i64>().unwrap_or(0)).unwrap_or(0) }
    pub fn list(&self) -> &[Y] {
        match self {
            Y::L(v) => v,
            _ => &[],
        }
    }
}

pub fn parse_f(s: &str) -> f32 {
    match s.trim() {
        "Infinity" => f32::INFINITY,
        "-Infinity" => f32::NEG_INFINITY,
        "NaN" => f32::NAN,
        t => t.parse::<f32>().unwrap_or(0.0),
    }
}

pub struct Doc {
    pub class_id: u32,
    pub file_id: i64,
    pub stripped: bool,
    /// Root key ("GameObject", "MonoBehaviour", ...).
    pub type_name: String,
    pub body: Y,
}

/// Splits a Unity YAML file into document headers + body text.
pub fn split_docs(text: &str) -> Vec<(u32, i64, bool, &str)> {
    let mut out = Vec::new();
    let mut starts: Vec<(usize, usize, u32, i64, bool)> = Vec::new(); // (header start, body start, cls, fid, stripped)
    let bytes = text.as_bytes();
    let mut pos = 0usize;
    while pos < bytes.len() {
        let end = text[pos..].find('\n').map(|e| pos + e).unwrap_or(bytes.len());
        let line = text[pos..end].trim_end_matches('\r');
        if let Some(rest) = line.strip_prefix("--- !u!") {
            let mut it = rest.split_whitespace();
            let cls = it.next().and_then(|c| c.parse::<u32>().ok()).unwrap_or(0);
            let fid = it.next().and_then(|a| a.strip_prefix('&')).and_then(|a| a.parse::<i64>().ok()).unwrap_or(0);
            let stripped = it.any(|w| w == "stripped");
            starts.push((pos, (end + 1).min(bytes.len()), cls, fid, stripped));
        }
        pos = end + 1;
    }
    for (i, s) in starts.iter().enumerate() {
        let body_end = starts.get(i + 1).map(|n| n.0).unwrap_or(bytes.len());
        out.push((s.2, s.3, s.4, &text[s.1..body_end.max(s.1)]));
    }
    out
}

struct Builder {
    stack: Vec<Frame>,
    root: Option<Y>,
}

enum Frame {
    Map(Vec<(String, Y)>, Option<String>),
    Seq(Vec<Y>),
}

impl Builder {
    fn push_value(&mut self, v: Y) {
        match self.stack.last_mut() {
            None => self.root = Some(v),
            Some(Frame::Seq(l)) => l.push(v),
            Some(Frame::Map(m, key)) => match key.take() {
                None => {
                    // A key: must be a scalar.
                    *key = Some(match v {
                        Y::S(s, _) => s,
                        _ => String::from("?"),
                    });
                }
                Some(k) => m.push((k, v)),
            },
        }
    }
}

impl MarkedEventReceiver for Builder {
    fn on_event(&mut self, ev: Event, _m: Marker) {
        match ev {
            Event::Scalar(s, style, _, _) => self.push_value(Y::S(s, style == TScalarStyle::Plain)),
            Event::MappingStart(..) => self.stack.push(Frame::Map(Vec::new(), None)),
            Event::SequenceStart(..) => self.stack.push(Frame::Seq(Vec::new())),
            Event::MappingEnd => {
                if let Some(Frame::Map(m, _)) = self.stack.pop() { self.push_value(Y::M(m)); }
            }
            Event::SequenceEnd => {
                if let Some(Frame::Seq(l)) = self.stack.pop() { self.push_value(Y::L(l)); }
            }
            _ => {}
        }
    }
}

pub fn parse_body(body: &str) -> Result<Y, String> {
    let mut b = Builder { stack: Vec::new(), root: None };
    let mut p = Parser::new_from_str(body);
    p.load(&mut b, false).map_err(|e| format!("{e}"))?;
    Ok(b.root.unwrap_or(Y::M(Vec::new())))
}

/// Whole file -> documents (bodies parsed). Errors name the document.
pub fn parse_file(text: &str) -> (Vec<Doc>, Vec<String>) {
    let mut docs = Vec::new();
    let mut errs = Vec::new();
    for (cls, fid, stripped, body) in split_docs(text) {
        match parse_body(body) {
            Ok(Y::M(mut m)) if !m.is_empty() => {
                let (k, v) = m.remove(0);
                docs.push(Doc { class_id: cls, file_id: fid, stripped, type_name: k, body: v });
            }
            Ok(_) => docs.push(Doc { class_id: cls, file_id: fid, stripped, type_name: String::new(), body: Y::M(Vec::new()) }),
            Err(e) => errs.push(format!("doc !u!{cls} &{fid}: {e}")),
        }
    }
    (docs, errs)
}
