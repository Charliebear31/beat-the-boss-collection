//! A small reader for Unity's serialized YAML (scenes, prefabs, materials as AssetRipper exports them).
//! Unity writes a fixed subset of YAML: `--- !u!<classID> &<fileID>` documents, block mappings by
//! indentation, block lists whose `- ` sits at the parent key's indent, flow maps `{x: 0, y: 1}` and
//! `[]`. That is all this handles; it is enough for component fields (ParticleSystem modules, curves,
//! gradients, LineRenderer parameters) and is used by tests and by converters, not by the shipped game.

#[derive(Clone, Debug, PartialEq)]
pub enum Node {
    Scalar(String),
    Map(Vec<(String, Node)>),
    List(Vec<Node>),
}

static NONE: Node = Node::Scalar(String::new());

impl Node {
    /// Child by key; `a.b.c` paths walk maps, a numeric part indexes a list. Missing -> empty scalar.
    pub fn at(&self, path: &str) -> &Node {
        let mut n = self;
        for part in path.split('.') {
            n = match n {
                Node::Map(kv) => match kv.iter().find(|(k, _)| k == part) {
                    Some((_, v)) => v,
                    None => return &NONE,
                },
                Node::List(l) => match part.parse::<usize>().ok().and_then(|i| l.get(i)) {
                    Some(v) => v,
                    None => return &NONE,
                },
                Node::Scalar(_) => return &NONE,
            };
        }
        n
    }
    pub fn has(&self, key: &str) -> bool {
        matches!(self, Node::Map(kv) if kv.iter().any(|(k, _)| k == key))
    }
    pub fn str(&self) -> &str {
        match self {
            Node::Scalar(s) => s,
            _ => "",
        }
    }
    pub fn f32(&self) -> f32 { self.f32_or(0.0) }
    pub fn f32_or(&self, d: f32) -> f32 {
        let s = self.str();
        match s {
            "Infinity" => f32::INFINITY,
            "-Infinity" => f32::NEG_INFINITY,
            "NaN" => f32::NAN,
            _ => s.parse().unwrap_or(d),
        }
    }
    pub fn i64(&self) -> i64 { self.str().parse().unwrap_or_else(|_| self.f32() as i64) }
    pub fn i32(&self) -> i32 { self.i64() as i32 }
    pub fn bool(&self) -> bool { self.i64() != 0 }
    pub fn list(&self) -> &[Node] {
        match self {
            Node::List(l) => l,
            _ => &[],
        }
    }
    pub fn entries(&self) -> &[(String, Node)] {
        match self {
            Node::Map(kv) => kv,
            _ => &[],
        }
    }
    /// `{x: .., y: .., z: ..}`
    pub fn vec3(&self) -> [f32; 3] { [self.at("x").f32(), self.at("y").f32(), self.at("z").f32()] }
    pub fn vec2(&self) -> [f32; 2] { [self.at("x").f32(), self.at("y").f32()] }
    /// `{r: .., g: .., b: .., a: ..}`, or Unity 4's packed ColorRGBA32 `{serializedVersion: 2, rgba: N}`.
    pub fn color(&self) -> [f32; 4] {
        if self.has("rgba") && !self.has("r") { return unpack_rgba32(self.at("rgba").i64()); }
        [self.at("r").f32(), self.at("g").f32(), self.at("b").f32(), self.at("a").f32()]
    }
    /// `{fileID: n, guid: g, type: t}` -> (fileID, guid)
    pub fn pptr(&self) -> (i64, &str) { (self.at("fileID").i64(), self.at("guid").str()) }
}

/// Unity's ColorRGBA32 as serialized (`rgba: N`): the bytes r, g, b, a in memory order, read as a
/// little-endian u32 (r = low byte), each /255.
pub fn unpack_rgba32(v: i64) -> [f32; 4] {
    let v = v as u32;
    let b = |s: u32| ((v >> s) & 0xff) as f32 / 255.0;
    [b(0), b(8), b(16), b(24)]
}

/// One `--- !u!<class> &<id>` document.
#[derive(Clone, Debug)]
pub struct Doc {
    pub class_id: u32,
    pub file_id: i64,
    pub stripped: bool,
    pub type_name: String,
    /// The mapping under `TypeName:`.
    pub body: Node,
}

/// Splits a Unity YAML file into its documents.
pub fn parse_file(text: &str) -> Vec<Doc> {
    let mut docs = Vec::new();
    let mut cur: Option<(u32, i64, bool)> = None;
    let mut lines: Vec<&str> = Vec::new();
    let flush = |cur: &Option<(u32, i64, bool)>, lines: &mut Vec<&str>, docs: &mut Vec<Doc>| {
        if let Some((c, id, st)) = *cur {
            let root = parse_lines(lines);
            let (name, body) = match root {
                Node::Map(mut kv) if !kv.is_empty() => kv.swap_remove(0),
                other => (String::new(), other),
            };
            docs.push(Doc { class_id: c, file_id: id, stripped: st, type_name: name, body });
        }
        lines.clear();
    };
    for line in text.lines() {
        if let Some(h) = line.strip_prefix("--- !u!") {
            flush(&cur, &mut lines, &mut docs);
            let mut it = h.split_whitespace();
            let c = it.next().unwrap_or("0").parse().unwrap_or(0);
            let id = it.next().unwrap_or("&0").trim_start_matches('&').parse().unwrap_or(0);
            let st = it.next() == Some("stripped");
            cur = Some((c, id, st));
        } else if line.starts_with('%') || line.starts_with("---") {
            continue;
        } else if cur.is_some() {
            lines.push(line);
        }
    }
    flush(&cur, &mut lines, &mut docs);
    docs
}

/// Parses a block of YAML lines (one document body) into a node.
pub fn parse_lines(raw: &[&str]) -> Node {
    let mut lines: Vec<(usize, String)> = Vec::with_capacity(raw.len());
    for l in raw {
        let t = l.trim_end();
        if t.trim().is_empty() { continue; }
        let ind = t.len() - t.trim_start().len();
        let body = t.trim_start();
        // Plain-scalar continuation lines (long strings Unity wraps): deeper indent, no "key:" and no "- ".
        if let Some(last) = lines.last_mut() {
            if ind > last.0 && !body.starts_with("- ") && body != "-" && !looks_like_key(body) && last.1.contains(": ") {
                last.1.push(' ');
                last.1.push_str(body);
                continue;
            }
        }
        lines.push((ind, body.to_string()));
    }
    let mut i = 0;
    if lines.is_empty() { return Node::Map(Vec::new()); }
    let ind = lines[0].0;
    parse_block(&mut lines, &mut i, ind)
}

fn looks_like_key(s: &str) -> bool {
    match s.find(':') {
        Some(p) => {
            let k = &s[..p];
            !k.is_empty() && !k.contains(' ') && (s.len() == p + 1 || s[p + 1..].starts_with(' '))
        }
        None => false,
    }
}

fn is_item(s: &str) -> bool { s == "-" || s.starts_with("- ") }

fn parse_block(lines: &mut Vec<(usize, String)>, i: &mut usize, ind: usize) -> Node {
    if *i < lines.len() && lines[*i].0 == ind && is_item(&lines[*i].1) {
        return parse_list(lines, i, ind);
    }
    let mut kv = Vec::new();
    while *i < lines.len() {
        let (li, ref s) = lines[*i];
        if li < ind || (li == ind && is_item(s)) { break; }
        if li > ind {
            // Stray deeper line: skip.
            *i += 1;
            continue;
        }
        let s = s.clone();
        *i += 1;
        let (k, rest) = split_key(&s);
        let v = if rest.is_empty() {
            if *i < lines.len() && lines[*i].0 > ind {
                let ci = lines[*i].0;
                parse_block(lines, i, ci)
            } else if *i < lines.len() && lines[*i].0 == ind && is_item(&lines[*i].1) {
                parse_list(lines, i, ind)
            } else {
                Node::Scalar(String::new())
            }
        } else {
            parse_inline(rest)
        };
        kv.push((k.to_string(), v));
    }
    Node::Map(kv)
}

fn parse_list(lines: &mut Vec<(usize, String)>, i: &mut usize, ind: usize) -> Node {
    let mut out = Vec::new();
    while *i < lines.len() {
        let (li, ref s) = lines[*i];
        if li != ind || !is_item(s) { break; }
        let content = if s == "-" { String::new() } else { s[2..].trim_start().to_string() };
        if content.is_empty() {
            *i += 1;
            if *i < lines.len() && lines[*i].0 > ind {
                let ci = lines[*i].0;
                out.push(parse_block(lines, i, ci));
            } else {
                out.push(Node::Scalar(String::new()));
            }
        } else if content.starts_with('{') || content.starts_with('[') || !looks_like_key(&content) {
            *i += 1;
            out.push(parse_inline(&content));
        } else {
            // "- key: v" starts a mapping at indent + 2.
            lines[*i] = (ind + 2, content);
            out.push(parse_block(lines, i, ind + 2));
        }
    }
    Node::List(out)
}

fn split_key(s: &str) -> (&str, &str) {
    match s.find(": ") {
        Some(p) => (&s[..p], s[p + 2..].trim()),
        None => (s.trim_end_matches(':'), ""),
    }
}

fn parse_inline(s: &str) -> Node {
    let s = s.trim();
    if s.starts_with('{') && s.ends_with('}') {
        let inner = &s[1..s.len() - 1];
        let mut kv = Vec::new();
        for part in split_top(inner) {
            let part = part.trim();
            if part.is_empty() { continue; }
            let (k, v) = match part.find(':') {
                Some(p) => (part[..p].trim(), part[p + 1..].trim()),
                None => (part, ""),
            };
            kv.push((k.to_string(), parse_inline(v)));
        }
        return Node::Map(kv);
    }
    if s.starts_with('[') && s.ends_with(']') {
        let inner = &s[1..s.len() - 1];
        return Node::List(split_top(inner).into_iter().map(str::trim).filter(|p| !p.is_empty()).map(parse_inline).collect());
    }
    Node::Scalar(unquote(s))
}

fn split_top(s: &str) -> Vec<&str> {
    let mut out = Vec::new();
    let (mut depth, mut start, mut q) = (0i32, 0usize, None::<char>);
    for (i, c) in s.char_indices() {
        match (q, c) {
            (Some(qc), _) if c == qc => q = None,
            (Some(_), _) => {}
            (None, '\'' | '"') => q = Some(c),
            (None, '{' | '[') => depth += 1,
            (None, '}' | ']') => depth -= 1,
            (None, ',') if depth == 0 => {
                out.push(&s[start..i]);
                start = i + 1;
            }
            _ => {}
        }
    }
    out.push(&s[start..]);
    out
}

fn unquote(s: &str) -> String {
    if s.len() >= 2 && s.starts_with('\'') && s.ends_with('\'') {
        return s[1..s.len() - 1].replace("''", "'");
    }
    if s.len() >= 2 && s.starts_with('"') && s.ends_with('"') {
        return s[1..s.len() - 1].replace("\\\"", "\"").replace("\\n", "\n").replace("\\\\", "\\");
    }
    s.to_string()
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn unity_shapes() {
        let t = "%YAML 1.1\n--- !u!198 &42\nParticleSystem:\n  a: 1\n  v: {x: 0, y: 2.5, z: -1}\n  m_Curve: []\n  m_Bursts:\n  - serializedVersion: 2\n    time: 0.5\n    countCurve:\n      scalar: 30\n  - serializedVersion: 2\n    time: 1\n  m_Materials:\n  - {fileID: 2100000, guid: abc, type: 2}\n  name: 'it''s'\n  sub:\n    k: v\n--- !u!1 &7 stripped\nGameObject:\n  m_Name: X\n";
        let d = parse_file(t);
        assert_eq!(d.len(), 2);
        assert_eq!(d[0].class_id, 198);
        assert_eq!(d[0].file_id, 42);
        assert_eq!(d[0].type_name, "ParticleSystem");
        let b = &d[0].body;
        assert_eq!(b.at("a").i32(), 1);
        assert_eq!(b.at("v").vec3(), [0.0, 2.5, -1.0]);
        assert_eq!(b.at("m_Curve").list().len(), 0);
        assert_eq!(b.at("m_Bursts").list().len(), 2);
        assert_eq!(b.at("m_Bursts.0.countCurve.scalar").f32(), 30.0);
        assert_eq!(b.at("m_Bursts.1.time").f32(), 1.0);
        assert_eq!(b.at("m_Materials.0").pptr(), (2100000, "abc"));
        assert_eq!(b.at("name").str(), "it's");
        assert_eq!(b.at("sub.k").str(), "v");
        assert!(d[1].stripped);
        assert_eq!(d[1].body.at("m_Name").str(), "X");
    }
}
