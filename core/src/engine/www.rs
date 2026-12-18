//! UnityEngine.WWW / WWWForm (Unity 4). The games' servers are gone, so requests never leave the
//! machine: each one is answered by a local handler registered for its host (btb1/gh_server.rs = the
//! Game Hive "KTB" server), which rebuilds the replies the game expects. A URL with no handler fails
//! like an offline device (`error` = "Could not resolve host").
//!
//! Porting rule: `WWW www = new WWW(url, form); yield return www;` becomes
//! `let www = WWW::new_post(url, &form); WWW::wait(&www).await;`.
//!
//! API fixed 2026-12-10 for the parallel BTB1 port; the bodies are filled by the engine-gaps job.

use crate::engine::Gc;

/// A request handler: (url, form fields in order) -> Ok(response text) or Err(error text).
pub type Handler = fn(&str, &[(String, String)]) -> Result<String, String>;

thread_local! {
    static HANDLERS: std::cell::RefCell<Vec<(&'static str, Handler)>> = std::cell::RefCell::new(Vec::new());
}

/// Registers the local server for every URL that starts with `prefix` (e.g. "http://gamehivegames.com/KTB/").
pub fn register_handler(prefix: &'static str, h: Handler) {
    HANDLERS.with(|v| v.borrow_mut().push((prefix, h)));
}

/// The error text of a request no local server answers (an offline device / dead host).
pub const NO_HOST_ERROR: &str = "Could not resolve host";

struct Pending {
    www: Gc<WWW>,
    fields: Vec<(String, String)>,
    frame: u64,
}

thread_local! {
    static PENDING: std::cell::RefCell<Vec<Pending>> = const { std::cell::RefCell::new(Vec::new()) };
}

/// The handler for `url`: the longest registered prefix that matches (case-insensitive scheme and host,
/// like a URL), or None.
pub fn handler_for(url: &str) -> Option<Handler> {
    let lower = url.to_ascii_lowercase();
    HANDLERS.with(|v| {
        v.borrow()
            .iter()
            .filter(|(p, _)| lower.starts_with(&p.to_ascii_lowercase()))
            .max_by_key(|(p, _)| p.len())
            .map(|(_, h)| *h)
    })
}

/// Answers one request now (what the local "network" does; used by `pump` and tests).
pub fn resolve(url: &str, fields: &[(String, String)]) -> Result<String, String> {
    match handler_for(url) {
        Some(h) => h(url, fields),
        None => Err(NO_HOST_ERROR.to_string()),
    }
}

/// Completes the requests made in an earlier frame (called once per frame by engine::tick, before Update,
/// so a coroutine that yields on a request resumes on the next frame like with a fast network).
pub fn pump() {
    let now = crate::engine::time::frame_count();
    let ready: Vec<Pending> = PENDING.with(|p| {
        let mut p = p.borrow_mut();
        let (ready, wait): (Vec<Pending>, Vec<Pending>) = p.drain(..).partition(|r| r.frame < now);
        *p = wait;
        ready
    });
    for r in ready {
        let res = resolve(&r.www.url, &r.fields);
        let w = r.www.m();
        match res {
            Ok(t) => { w.text = t; w.error = None; }
            Err(e) => {
                crate::info!("WWW {}: error '{e}'", w.url);
                w.text = String::new();
                w.error = Some(e);
            }
        }
        w.done = true;
    }
}

/// Requests not answered yet (tests / diagnostics).
pub fn pending_count() -> usize { PENDING.with(|p| p.borrow().len()) }

#[derive(Clone, Default)]
pub struct WWWForm {
    pub fields: Vec<(String, String)>,
}

impl WWWForm {
    pub fn new() -> Self { Self::default() }
    pub fn add_field(&mut self, name: &str, value: &str) { self.fields.push((name.to_string(), value.to_string())); }
    pub fn add_field_int(&mut self, name: &str, value: i32) { self.fields.push((name.to_string(), value.to_string())); }
}

#[derive(Clone, Default)]
pub struct WWW {
    pub url: String,
    pub done: bool,
    pub error: Option<String>,
    pub text: String,
}

impl WWW {
    /// `new WWW(url)` (GET).
    pub fn new(url: &str) -> Gc<WWW> { Self::new_post(url, &WWWForm::default()) }
    /// `new WWW(url, form)` (POST).
    pub fn new_post(url: &str, form: &WWWForm) -> Gc<WWW> {
        let w = Gc::new(WWW { url: url.to_string(), done: false, error: None, text: String::new() });
        let frame = crate::engine::time::frame_count();
        PENDING.with(|p| p.borrow_mut().push(Pending { www: w.clone(), fields: form.fields.clone(), frame }));
        w
    }
    /// `yield return www;`
    pub async fn wait(www: &Gc<WWW>) {
        let w = www.clone();
        crate::engine::coroutine::wait_until(move || w.done).await;
    }
    pub fn is_done(&self) -> bool { self.done }
    /// C# `www.error` (null = None).
    pub fn error(&self) -> Option<String> { self.error.clone() }
    /// C# `www.text`.
    pub fn text(&self) -> String { self.text.clone() }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn echo(url: &str, f: &[(String, String)]) -> Result<String, String> {
        Ok(format!("{}|{}", url, f.iter().map(|(k, v)| format!("{k}={v}")).collect::<Vec<_>>().join("&")))
    }
    fn deeper(_: &str, _: &[(String, String)]) -> Result<String, String> { Ok("deep".into()) }

    #[test]
    fn handlers_by_prefix_and_no_host() {
        register_handler("http://test.example/", echo);
        register_handler("http://test.example/deep/", deeper);
        let mut f = WWWForm::new();
        f.add_field("a", "1");
        f.add_field_int("b", 2);
        assert_eq!(resolve("http://test.example/x.php", &f.fields).unwrap(), "http://test.example/x.php|a=1&b=2");
        assert_eq!(resolve("HTTP://TEST.example/deep/y", &[]).unwrap(), "deep");
        assert_eq!(resolve("http://other.example/", &[]).unwrap_err(), "Could not resolve host");
    }

    #[test]
    fn request_completes_on_a_later_frame() {
        register_handler("http://frame.example/", echo);
        let w = WWW::new("http://frame.example/p");
        assert!(!w.is_done());
        // Same frame: still pending.
        pump();
        assert!(!w.done);
        assert!(pending_count() >= 1);
        crate::engine::time::begin_frame(1.0 / 60.0);
        pump();
        assert!(w.done);
        assert_eq!(w.error, None);
        assert_eq!(w.text, "http://frame.example/p|");
        let bad = WWW::new("http://nowhere.example/");
        crate::engine::time::begin_frame(1.0 / 60.0);
        pump();
        assert!(bad.done);
        assert_eq!(bad.error.as_deref(), Some("Could not resolve host"));
        assert_eq!(bad.text, "");
    }
}