//! TMPro.TMP_Dropdown: options, value, caption, and the list made from the template (instantiated under
//! the template's parent with its own override-sorting Canvas 30000, items cloned from the template's
//! Toggle, explicit up/down navigation, a full-screen blocker that closes it, flipping when the list
//! would leave the canvas). The fade-in is instant.

use super::canvas::{canvas_of, fresh_base, Canvas, CanvasGroup, GraphicRaycaster};
use super::clone::instantiate_ui;
use super::events::EventSystem;
use super::graphic::{Image, Sprite};
use super::rect::{new_ui_object, RectTransformExt};
use super::selectable::{NavigationMode, Selectable, SelectableRef};
use super::text::TextMeshProUgui;
use super::widgets::{Button, Toggle};
use super::UnityEvent;
use crate::engine::gc::{Gc, WeakGc};
use crate::engine::scene::{add_component, destroy, set_active, Base, Component, GameObject, Remap, Transform};
use glam::{Vec2, Vec4};

#[derive(Clone, Default)]
pub struct OptionData {
    pub text: String,
    pub image: Option<Gc<Sprite>>,
}

#[derive(Clone)]
pub struct TmpDropdown {
    pub base: Base,
    pub sel: Selectable,
    pub template: Option<Gc<Transform>>,
    pub caption_text: Option<WeakGc<GameObject>>,
    pub caption_image: Option<WeakGc<GameObject>>,
    pub item_text: Option<WeakGc<GameObject>>,
    pub item_image: Option<WeakGc<GameObject>>,
    pub options: Vec<OptionData>,
    pub value: i32,
    pub alpha_fade_speed: f32,
    pub on_value_changed: UnityEvent<i32>,
    pub(crate) list: Option<Gc<GameObject>>,
    pub(crate) blocker: Option<Gc<GameObject>>,
    pub(crate) items: Vec<Gc<Toggle>>,
}

impl Default for TmpDropdown {
    fn default() -> Self {
        TmpDropdown {
            base: Base::default(),
            sel: Selectable::default(),
            template: None,
            caption_text: None,
            caption_image: None,
            item_text: None,
            item_image: None,
            options: Vec::new(),
            value: 0,
            alpha_fade_speed: 0.15,
            on_value_changed: UnityEvent::default(),
            list: None,
            blocker: None,
            items: Vec::new(),
        }
    }
}

impl Component for TmpDropdown {
    crate::component_base!(TmpDropdown, 0);
    fn on_enable(self: Gc<Self>) { SelectableRef::Dropdown(self.clone()).register(); self.refresh_shown_value(); }
    fn on_disable(self: Gc<Self>) {
        self.immediate_destroy_list();
        SelectableRef::Dropdown(self).unregister();
    }
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        Some(Box::new(TmpDropdown { base: fresh_base(&self.base), list: None, blocker: None, items: Vec::new(), ..self.clone() }))
    }
    fn remap(&mut self, map: &Remap) {
        self.sel.remap_refs(map);
        if let Some(t) = self.template.clone() { self.template = Some(map.transform(&t)); }
        for o in [&mut self.caption_text, &mut self.caption_image, &mut self.item_text, &mut self.item_image] {
            if let Some(g) = o.as_ref().and_then(|g| g.upgrade()) { *o = Some(map.go(&g).downgrade()); }
        }
    }
}

/// Marks a dropdown list item (TMP_Dropdown.DropdownItem): Cancel on it closes the list.
#[derive(Clone, Default)]
pub struct DropdownItem {
    pub base: Base,
    pub dropdown: Option<WeakGc<TmpDropdown>>,
    pub index: i32,
}

impl Component for DropdownItem {
    crate::component_base!(DropdownItem, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(DropdownItem { base: super::canvas::fresh_base(&self.base), ..self.clone() })) }
}

pub(crate) fn is_item(go: &Gc<GameObject>) -> bool { go.get_component::<DropdownItem>().is_some() }

/// DropdownItem.OnCancel.
pub(crate) fn item_cancel(go: &Gc<GameObject>) -> bool {
    match go.get_component::<DropdownItem>().and_then(|i| i.dropdown.as_ref().and_then(|d| d.upgrade())) {
        Some(d) => { d.hide(); true }
        None => false,
    }
}

fn path_from(root: &Gc<Transform>, t: &Gc<Transform>) -> Option<Vec<usize>> {
    let mut v = Vec::new();
    let mut cur = t.clone();
    while !Gc::ptr_eq(&cur, root) {
        let p = cur.parent()?;
        v.push(p.children.iter().position(|c| Gc::ptr_eq(c, &cur))?);
        cur = p;
    }
    v.reverse();
    Some(v)
}
fn follow(root: &Gc<Transform>, path: &[usize]) -> Option<Gc<Transform>> {
    let mut cur = root.clone();
    for &i in path { cur = cur.children.get(i)?.clone(); }
    Some(cur)
}

impl TmpDropdown {
    fn r(self: &Gc<Self>) -> SelectableRef { SelectableRef::Dropdown(self.clone()) }
    pub fn is_expanded(&self) -> bool { self.list.is_some() }
    pub fn add_options(self: &Gc<Self>, opts: &[&str]) {
        self.m().options.extend(opts.iter().map(|s| OptionData { text: s.to_string(), image: None }));
        self.refresh_shown_value();
    }
    pub fn add_option_strings(self: &Gc<Self>, opts: Vec<String>) {
        self.m().options.extend(opts.into_iter().map(|text| OptionData { text, image: None }));
        self.refresh_shown_value();
    }
    pub fn clear_options(self: &Gc<Self>) { let s = self.m(); s.options.clear(); s.value = 0; self.refresh_shown_value(); }
    pub fn set_value(self: &Gc<Self>, v: i32) { self.set(v, true); }
    pub fn set_value_without_notify(self: &Gc<Self>, v: i32) { self.set(v, false); }
    fn set(self: &Gc<Self>, v: i32, send: bool) {
        let s = self.m();
        let n = if s.options.is_empty() { 0 } else { v.clamp(0, s.options.len() as i32 - 1) };
        if s.value == n { self.refresh_shown_value(); return; }
        s.value = n;
        self.refresh_shown_value();
        if send { self.on_value_changed.invoke(n); }
    }
    pub fn refresh_shown_value(self: &Gc<Self>) {
        let s = self.m();
        let text = s.options.get(s.value.max(0) as usize).map(|o| o.text.clone()).unwrap_or_default();
        if let Some(t) = s.caption_text.as_ref().and_then(|g| g.upgrade()).and_then(|g| g.get_component::<TextMeshProUgui>()) { t.set_text(&text); }
        if let Some(i) = s.caption_image.as_ref().and_then(|g| g.upgrade()).and_then(|g| g.get_component::<Image>()) {
            let sp = s.options.get(s.value.max(0) as usize).and_then(|o| o.image.clone());
            let im = i.m();
            im.base.enabled = sp.is_some();
            im.sprite = sp;
        }
    }

    /// TMP_Dropdown.Show.
    pub fn show(self: &Gc<Self>) {
        let r = self.r();
        if !r.is_active() || !r.is_interactable() || self.list.is_some() { return; }
        let Some(tpl) = self.template.clone() else { crate::warn!("dropdown without template"); return };
        let Some(root_canvas) = canvas_of(&self.base.transform()).map(|c| c.root_canvas()) else { return };
        let tgo = tpl.game_object();
        // Template paths of the item toggle and text, to find them in the copy.
        let Some(item_toggle) = tgo.get_component_in_children::<Toggle>(true) else { crate::warn!("dropdown template has no Toggle item"); return };
        let item_path = path_from(&tpl, &item_toggle.base.transform());
        let text_path = self.item_text.as_ref().and_then(|g| g.upgrade()).and_then(|g| path_from(&tpl, &g.transform));
        let image_path = self.item_image.as_ref().and_then(|g| g.upgrade()).and_then(|g| path_from(&tpl, &g.transform));
        let list = instantiate_ui(&tgo, tpl.parent().as_ref());
        list.clone().name = "Dropdown List".into();
        if list.get_component::<Canvas>().is_none() {
            add_component(&list, Canvas { override_sorting: true, sorting_order: 30000, ..Default::default() });
            add_component(&list, GraphicRaycaster::default());
            add_component(&list, CanvasGroup::default());
        }
        set_active(&list, true);
        let lt = list.transform.clone();
        let Some(item_t) = item_path.as_ref().and_then(|p| follow(&lt, p)) else { return };
        let item_go = item_t.game_object();
        let Some(content) = item_t.parent() else { return };
        // Unity: itemSize and the offsets of the template item inside the content.
        let ir = item_t.rect();
        let cr = content.rect();
        let item_size = ir.size();
        let ilp = Vec2::new(item_t.local_position.x, item_t.local_position.y);
        let off_min = ir.min() - cr.min() + ilp;
        let off_max = ir.max() - cr.max() + ilp;
        let n = self.options.len();
        let me = self.downgrade();
        let mut items: Vec<Gc<Toggle>> = Vec::new();
        for (i, o) in self.options.iter().enumerate() {
            let ig = instantiate_ui(&item_go, Some(&content));
            set_active(&ig, true);
            ig.clone().name = format!("Item {}: {}", i, o.text);
            let it = ig.transform.clone();
            if let Some(tp) = text_path.as_ref().and_then(|p| item_path.as_ref().filter(|q| p.len() >= q.len()).map(|q| p[q.len()..].to_vec())) {
                if let Some(tt) = follow(&it, &tp).and_then(|t| t.game_object().get_component::<TextMeshProUgui>()) { tt.set_text(&o.text); }
            }
            if let Some(ip) = image_path.as_ref().and_then(|p| item_path.as_ref().filter(|q| p.len() >= q.len()).map(|q| p[q.len()..].to_vec())) {
                if let Some(im) = follow(&it, &ip).and_then(|t| t.game_object().get_component::<Image>()) {
                    let m = im.m();
                    m.base.enabled = o.image.is_some();
                    m.sprite = o.image.clone();
                }
            }
            let tog = ig.get_component::<Toggle>().unwrap();
            tog.set_is_on_without_notify(i as i32 == self.value);
            add_component(&ig, DropdownItem { base: Base::default(), dropdown: Some(me.clone()), index: i as i32 });
            let me2 = me.clone();
            let idx = i as i32;
            tog.m().on_value_changed.add_listener(move |_| { if let Some(d) = me2.upgrade() { d.on_select_item(idx); } });
            items.push(tog);
        }
        set_active(&item_go, false);
        // Explicit navigation down the list.
        for (i, t) in items.iter().enumerate() {
            let nav = &mut t.m().sel.navigation;
            nav.mode = NavigationMode::Explicit;
            nav.select_on_up = if i > 0 { Some(items[i - 1].base.game_object().downgrade()) } else { None };
            nav.select_on_down = if i + 1 < n { Some(items[i + 1].base.game_object().downgrade()) } else { None };
        }
        // Reposition (TMP_Dropdown.Show).
        let mut sd = content.size_delta();
        sd.y = item_size.y * n as f32 + off_min.y - off_max.y;
        content.set_size_delta(sd);
        let extra = lt.rect().height - content.rect().height;
        if extra > 0.0 { let mut s = lt.size_delta(); s.y -= extra; lt.set_size_delta(s); }
        for (i, t) in items.iter().enumerate() {
            let it = t.base.transform();
            let (amin, amax) = (it.anchor_min(), it.anchor_max());
            it.set_anchors(Vec2::new(amin.x, 0.0), Vec2::new(amax.x, 0.0));
            let ap = it.anchored_position();
            it.set_anchored_position(Vec2::new(ap.x, off_min.y + item_size.y * (n - 1 - i) as f32 + item_size.y * it.pivot().y));
            let s = it.size_delta();
            it.set_size_delta(Vec2::new(s.x, item_size.y));
        }
        // Flip up if the list leaves the canvas.
        let canvas_t = root_canvas.base.transform();
        let cw = canvas_t.get_world_corners();
        let lw = lt.get_world_corners();
        if lw[0].y < cw[0].y - 0.5 || lw[2].y > cw[2].y + 0.5 {
            let (amin, amax, p, ap) = (lt.anchor_min(), lt.anchor_max(), lt.pivot(), lt.anchored_position());
            lt.set_anchors(Vec2::new(amin.x, 1.0 - amax.y), Vec2::new(amax.x, 1.0 - amin.y));
            lt.set_pivot(Vec2::new(p.x, 1.0 - p.y));
            lt.set_anchored_position(Vec2::new(ap.x, -ap.y));
        }
        // Blocker: full screen under the list (sorting 29999), closes it.
        let blocker = new_ui_object("Blocker", Some(&canvas_t));
        blocker.transform.set_anchors(Vec2::ZERO, Vec2::ONE);
        blocker.transform.set_size_delta(Vec2::ZERO);
        add_component(&blocker, Canvas { override_sorting: true, sorting_order: 29999, ..Default::default() });
        add_component(&blocker, GraphicRaycaster::default());
        add_component(&blocker, Image::new(Vec4::ZERO, None, super::graphic::ImageType::Simple));
        let b = add_component(&blocker, Button::default());
        let me3 = me.clone();
        b.m().on_click.add_listener(move |_| { if let Some(d) = me3.upgrade() { d.hide(); } });
        let s = self.m();
        s.list = Some(list);
        s.blocker = Some(blocker);
        if let Some(sel) = items.get(self.value.max(0) as usize) { EventSystem::set_selected(Some(&sel.base.game_object())); }
        s.items = items;
    }

    fn on_select_item(self: &Gc<Self>, idx: i32) {
        if let Some(t) = self.items.get(idx as usize).cloned() { if !t.is_on { t.set_is_on_without_notify(true); } }
        self.set_value(idx);
        self.hide();
    }

    fn immediate_destroy_list(self: &Gc<Self>) {
        let s = self.m();
        for g in [s.list.take(), s.blocker.take()].into_iter().flatten() {
            set_active(&g, false);
            destroy(&g);
        }
        s.items.clear();
    }

    /// TMP_Dropdown.Hide (and select the dropdown again).
    pub fn hide(self: &Gc<Self>) {
        if self.list.is_none() { return; }
        self.immediate_destroy_list();
        if self.r().is_active() { EventSystem::set_selected(Some(&self.base.game_object())); }
    }
}
