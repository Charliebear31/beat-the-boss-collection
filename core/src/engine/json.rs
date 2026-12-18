//! LitJson (the JSON library BTB1's PlayHaven plugin uses): `JsonMapper.ToObject(string)` -> `JsonData`, its
//! indexer, the explicit casts and `ToJson()`, with LitJson's rules:
//! - numbers: a token with '.', 'e' or 'E' is a double; else an int if it fits Int32, else a long;
//! - objects keep their members in input order (ToJson writes them in that order; a repeated key keeps its
//!   first position and takes the last value);
//! - `data[key]` on an object with no such key throws KeyNotFoundException, on a non-object
//!   InvalidOperationException; a JSON `null` member reads as a null reference;
//! - `(int)data` / `(string)data` / ... throw InvalidCastException when the value is of another type;
//! - ToJson: compact, strings escaped like LitJson's JsonWriter (\uXXXX upper-case hex for characters outside
//!   32..126), doubles as `ToString()` with ".0" added when the text has no '.' or 'E'.

use super::gc::Gc;

/// `LitJson.JsonType` with the value.
#[derive(Clone, Default)]
pub enum Json {
    #[default]
    None,
    Object(Vec<(String, Option<Gc<JsonData>>)>),
    Array(Vec<Option<Gc<JsonData>>>),
    String(String),
    Int(i32),
    Long(i64),
    Double(f64),
    Boolean(bool),
}

/// `LitJson.JsonData`.
#[derive(Clone, Default)]
pub struct JsonData {
    pub value: Json,
}

impl std::fmt::Debug for JsonData {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result { write!(f, "JsonData({})", self.to_json()) }
}

impl JsonData {
    pub fn new(value: Json) -> Gc<JsonData> { Gc::new(JsonData { value }) }

    /// `JsonMapper.ToObject(json)` (None = the text is `null`). Err = LitJson's JsonException.
    pub fn to_object(json: &str) -> Result<Option<Gc<JsonData>>, String> {
        let mut p = Parser { s: json.as_bytes(), i: 0, src: json };
        p.ws();
        let v = p.value()?;
        p.ws();
        if p.i != p.s.len() { return Err(format!("JsonException: Invalid token at position {}", p.i)); }
        Ok(v)
    }

    /// `data.IsObject` / `IsArray` / ... (`GetJsonType`).
    pub fn is_object(&self) -> bool { matches!(self.value, Json::Object(_)) }
    pub fn is_array(&self) -> bool { matches!(self.value, Json::Array(_)) }
    pub fn is_string(&self) -> bool { matches!(self.value, Json::String(_)) }
    pub fn is_int(&self) -> bool { matches!(self.value, Json::Int(_)) }
    pub fn is_long(&self) -> bool { matches!(self.value, Json::Long(_)) }
    pub fn is_double(&self) -> bool { matches!(self.value, Json::Double(_)) }
    pub fn is_boolean(&self) -> bool { matches!(self.value, Json::Boolean(_)) }

    /// `data[key]`.
    pub fn item(&self, key: &str) -> Result<Option<Gc<JsonData>>, String> {
        match &self.value {
            Json::Object(m) => m.iter().find(|(k, _)| k == key).map(|(_, v)| v.clone())
                .ok_or_else(|| format!("KeyNotFoundException: The given key '{key}' was not present in the dictionary.")),
            _ => Err("InvalidOperationException: Instance of JsonData is not a dictionary".into()),
        }
    }
    /// `data[index]`.
    pub fn at(&self, i: i32) -> Result<Option<Gc<JsonData>>, String> {
        match &self.value {
            Json::Array(a) => a.get(i.max(0) as usize).filter(|_| i >= 0).cloned().ok_or_else(|| "ArgumentOutOfRangeException: index".into()),
            Json::Object(m) => m.get(i.max(0) as usize).filter(|_| i >= 0).map(|e| e.1.clone()).ok_or_else(|| "ArgumentOutOfRangeException: index".into()),
            _ => Err("InvalidOperationException: Instance of JsonData is not a collection".into()),
        }
    }
    /// `data.Count`.
    pub fn count(&self) -> Result<i32, String> {
        match &self.value {
            Json::Array(a) => Ok(a.len() as i32),
            Json::Object(m) => Ok(m.len() as i32),
            _ => Err("InvalidOperationException: Instance of JsonData is not a collection".into()),
        }
    }
    /// `data.Keys`.
    pub fn keys(&self) -> Result<Vec<String>, String> {
        match &self.value {
            Json::Object(m) => Ok(m.iter().map(|e| e.0.clone()).collect()),
            _ => Err("InvalidOperationException: Instance of JsonData is not a dictionary".into()),
        }
    }
    /// `(int)data`.
    pub fn as_i32(&self) -> Result<i32, String> {
        match self.value { Json::Int(v) => Ok(v), _ => Err("InvalidCastException: Instance of JsonData doesn't hold an int".into()) }
    }
    /// `(long)data`.
    pub fn as_i64(&self) -> Result<i64, String> {
        match self.value { Json::Long(v) => Ok(v), _ => Err("InvalidCastException: Instance of JsonData doesn't hold a long".into()) }
    }
    /// `(double)data`.
    pub fn as_f64(&self) -> Result<f64, String> {
        match self.value { Json::Double(v) => Ok(v), _ => Err("InvalidCastException: Instance of JsonData doesn't hold a double".into()) }
    }
    /// `(bool)data`.
    pub fn as_bool(&self) -> Result<bool, String> {
        match self.value { Json::Boolean(v) => Ok(v), _ => Err("InvalidCastException: Instance of JsonData doesn't hold a boolean".into()) }
    }
    /// `(string)data`.
    pub fn as_string(&self) -> Result<String, String> {
        match &self.value { Json::String(v) => Ok(v.clone()), _ => Err("InvalidCastException: Instance of JsonData doesn't hold a string".into()) }
    }

    /// `data.ToJson()`.
    pub fn to_json(&self) -> String {
        let mut out = String::new();
        write_value(&mut out, &self.value);
        out
    }
    /// `data.ToString()` (LitJson: the scalar's own ToString, "JsonData object" / "JsonData array").
    pub fn to_string_cs(&self) -> String {
        match &self.value {
            Json::None => String::new(),
            Json::Object(_) => "JsonData object".into(),
            Json::Array(_) => "JsonData array".into(),
            Json::String(s) => s.clone(),
            Json::Int(v) => v.to_string(),
            Json::Long(v) => v.to_string(),
            Json::Double(v) => super::clr::f64_to_string(*v),
            Json::Boolean(b) => if *b { "True".into() } else { "False".into() },
        }
    }
}

fn write_string(out: &mut String, s: &str) {
    out.push('"');
    for c in s.encode_utf16() {
        match c {
            0x0A => out.push_str("\\n"),
            0x0D => out.push_str("\\r"),
            0x09 => out.push_str("\\t"),
            0x22 => out.push_str("\\\""),
            0x5C => out.push_str("\\\\"),
            0x0C => out.push_str("\\f"),
            0x08 => out.push_str("\\b"),
            32..=126 => out.push(c as u8 as char),
            _ => out.push_str(&format!("\\u{c:04X}")),
        }
    }
    out.push('"');
}

fn write_opt(out: &mut String, v: &Option<Gc<JsonData>>) {
    match v { Some(d) => write_value(out, &d.value), None => out.push_str("null") }
}

fn write_value(out: &mut String, v: &Json) {
    match v {
        Json::None => {}
        Json::Object(m) => {
            out.push('{');
            for (i, (k, x)) in m.iter().enumerate() {
                if i > 0 { out.push(','); }
                write_string(out, k);
                out.push(':');
                write_opt(out, x);
            }
            out.push('}');
        }
        Json::Array(a) => {
            out.push('[');
            for (i, x) in a.iter().enumerate() {
                if i > 0 { out.push(','); }
                write_opt(out, x);
            }
            out.push(']');
        }
        Json::String(s) => write_string(out, s),
        Json::Int(n) => out.push_str(&n.to_string()),
        Json::Long(n) => out.push_str(&n.to_string()),
        Json::Double(d) => {
            let s = super::clr::f64_to_string(*d);
            out.push_str(&s);
            if !s.contains('.') && !s.contains('E') { out.push_str(".0"); }
        }
        Json::Boolean(b) => out.push_str(if *b { "true" } else { "false" }),
    }
}

struct Parser<'a> {
    s: &'a [u8],
    i: usize,
    src: &'a str,
}

impl Parser<'_> {
    fn err<T>(&self, what: &str) -> Result<T, String> { Err(format!("JsonException: {what} at position {}", self.i)) }
    fn ws(&mut self) {
        while self.i < self.s.len() && matches!(self.s[self.i], b' ' | b'\t' | b'\r' | b'\n') { self.i += 1; }
    }
    fn lit(&mut self, word: &str) -> bool {
        if self.s[self.i..].starts_with(word.as_bytes()) { self.i += word.len(); true } else { false }
    }
    fn value(&mut self) -> Result<Option<Gc<JsonData>>, String> {
        if self.i >= self.s.len() { return self.err("Input doesn't evaluate to proper JSON text"); }
        let c = self.s[self.i];
        let v = match c {
            b'{' => self.object()?,
            b'[' => self.array()?,
            b'"' | b'\'' => Json::String(self.string()?),
            b'-' | b'0'..=b'9' => self.number()?,
            _ if self.lit("true") => Json::Boolean(true),
            _ if self.lit("false") => Json::Boolean(false),
            _ if self.lit("null") => return Ok(None),
            _ => return self.err("Invalid character"),
        };
        Ok(Some(JsonData::new(v)))
    }
    fn object(&mut self) -> Result<Json, String> {
        self.i += 1;
        let mut m: Vec<(String, Option<Gc<JsonData>>)> = Vec::new();
        self.ws();
        if self.s.get(self.i) == Some(&b'}') { self.i += 1; return Ok(Json::Object(m)); }
        loop {
            self.ws();
            if !matches!(self.s.get(self.i), Some(b'"') | Some(b'\'')) { return self.err("Expected a property name"); }
            let k = self.string()?;
            self.ws();
            if self.s.get(self.i) != Some(&b':') { return self.err("Expected ':'"); }
            self.i += 1;
            self.ws();
            let v = self.value()?;
            match m.iter_mut().find(|e| e.0 == k) { Some(e) => e.1 = v, None => m.push((k, v)) }
            self.ws();
            match self.s.get(self.i) {
                Some(b',') => self.i += 1,
                Some(b'}') => { self.i += 1; return Ok(Json::Object(m)); }
                _ => return self.err("Expected ',' or '}'"),
            }
        }
    }
    fn array(&mut self) -> Result<Json, String> {
        self.i += 1;
        let mut a = Vec::new();
        self.ws();
        if self.s.get(self.i) == Some(&b']') { self.i += 1; return Ok(Json::Array(a)); }
        loop {
            self.ws();
            a.push(self.value()?);
            self.ws();
            match self.s.get(self.i) {
                Some(b',') => self.i += 1,
                Some(b']') => { self.i += 1; return Ok(Json::Array(a)); }
                _ => return self.err("Expected ',' or ']'"),
            }
        }
    }
    fn hex4(&mut self) -> Result<u16, String> {
        let h = self.src.get(self.i..self.i + 4).ok_or_else(|| "JsonException: bad \\u escape".to_string())?;
        let v = u16::from_str_radix(h, 16).map_err(|_| "JsonException: bad \\u escape".to_string())?;
        self.i += 4;
        Ok(v)
    }
    fn string(&mut self) -> Result<String, String> {
        let q = self.s[self.i];
        self.i += 1;
        let mut units: Vec<u16> = Vec::new();
        loop {
            let Some(&c) = self.s.get(self.i) else { return self.err("Unterminated string") };
            if c == q { self.i += 1; break; }
            if c == b'\\' {
                self.i += 1;
                let Some(&e) = self.s.get(self.i) else { return self.err("Unterminated string") };
                self.i += 1;
                match e {
                    b'"' | b'\'' | b'\\' | b'/' => units.push(e as u16),
                    b'b' => units.push(8),
                    b'f' => units.push(12),
                    b'n' => units.push(10),
                    b'r' => units.push(13),
                    b't' => units.push(9),
                    b'u' => { let v = self.hex4()?; units.push(v); }
                    _ => return self.err("Invalid escape"),
                }
                continue;
            }
            // A UTF-8 character: copy it as UTF-16 units.
            let rest = &self.src[self.i..];
            let ch = rest.chars().next().unwrap();
            let mut buf = [0u16; 2];
            units.extend_from_slice(ch.encode_utf16(&mut buf));
            self.i += ch.len_utf8();
        }
        Ok(String::from_utf16_lossy(&units))
    }
    fn number(&mut self) -> Result<Json, String> {
        let start = self.i;
        if self.s[self.i] == b'-' { self.i += 1; }
        while self.i < self.s.len() && matches!(self.s[self.i], b'0'..=b'9' | b'.' | b'e' | b'E' | b'+' | b'-') { self.i += 1; }
        let t = &self.src[start..self.i];
        if t.contains(['.', 'e', 'E']) {
            return super::clr::try_parse_f64(t).map(Json::Double).map_or_else(|| self.err("Invalid number"), Ok);
        }
        if let Ok(v) = t.parse::<i32>() { return Ok(Json::Int(v)); }
        if let Ok(v) = t.parse::<i64>() { return Ok(Json::Long(v)); }
        self.err("Invalid number")
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn parse_index_cast_and_write() {
        let d = JsonData::to_object(r#"{"hash":12,"name":"x\"y","big":3000000000,"f":1.5,"e":2E3,"n":null,"a":[true,{}],"u":"\u00e9"}"#).unwrap().unwrap();
        assert_eq!(d.item("hash").unwrap().unwrap().as_i32().unwrap(), 12);
        assert_eq!(d.item("name").unwrap().unwrap().as_string().unwrap(), "x\"y");
        assert_eq!(d.item("big").unwrap().unwrap().as_i64().unwrap(), 3_000_000_000);
        assert!(d.item("big").unwrap().unwrap().as_i32().is_err());
        assert_eq!(d.item("f").unwrap().unwrap().as_f64().unwrap(), 1.5);
        assert!(d.item("n").unwrap().is_none());
        assert!(d.item("missing").unwrap_err().starts_with("KeyNotFoundException"));
        assert!(d.item("hash").unwrap().unwrap().item("x").unwrap_err().starts_with("InvalidOperationException"));
        assert_eq!(d.to_json(), r#"{"hash":12,"name":"x\"y","big":3000000000,"f":1.5,"e":2000.0,"n":null,"a":[true,{}],"u":"\u00E9"}"#);
        assert_eq!(d.item("u").unwrap().unwrap().as_string().unwrap(), "\u{e9}");
        assert!(JsonData::to_object("{").is_err());
        assert!(JsonData::to_object("null").unwrap().is_none());
    }
}
