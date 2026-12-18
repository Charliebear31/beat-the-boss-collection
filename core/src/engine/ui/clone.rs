//! Object.Instantiate for UI hierarchies (DynaGUI instantiates its tmp_* templates; TMP_Dropdown its
//! list template). Copies GameObjects, Transforms/RectTransforms (keeping anchoredPosition under the new
//! parent, like Instantiate(original, parent)) and every UI component, remaps references inside the
//! copied tree, then activates it so Awake/OnEnable run after the whole copy exists (Unity's order).
//! Components of other types are skipped with a warning (the general Instantiate belongs to scene.rs).

use super::canvas::{fresh_base, Canvas, CanvasGroup, CanvasScaler, GraphicRaycaster};
use super::dropdown::{DropdownItem, TmpDropdown};
use super::events::EventTrigger;
use super::graphic::{Image, RawImage};
use super::input_field::TmpInputField;
use super::layout::{ContentSizeFitter, GridLayoutGroup, HorizontalLayoutGroup, LayoutElement, VerticalLayoutGroup};
use super::mask::{Mask, RectMask2D};
use super::rect::{sync_tree, RectTransformExt};
use super::scroll::{ScrollRect, Scrollbar};
use super::text::{TextMeshPro, TextMeshProUgui};
use super::widgets::{Button, Slider, Toggle, ToggleGroup};
use crate::engine::gc::Gc;
use crate::engine::scene::{add_component, set_active, set_parent, CompSlot, Component, GameObject, Remap, Transform};

fn copy_comp(slot: &CompSlot, go: &Gc<GameObject>) -> bool {
    macro_rules! try_types {
        ($($t:ty),*) => {
            $(
                if let Some(x) = Gc::<$t>::from_any(&slot.any) {
                    let mut c: $t = (*x).clone();
                    *c.base_mut() = fresh_base(x.base());
                    add_component(go, c);
                    return true;
                }
            )*
        };
    }
    try_types!(
        Canvas, CanvasScaler, CanvasGroup, GraphicRaycaster, Image, RawImage, TextMeshProUgui, TextMeshPro, Mask, RectMask2D,
        LayoutElement, HorizontalLayoutGroup, VerticalLayoutGroup, GridLayoutGroup, ContentSizeFitter, Button, Toggle, ToggleGroup,
        Slider, Scrollbar, ScrollRect, TmpDropdown, DropdownItem, TmpInputField, EventTrigger
    );
    false
}

fn copy_tree(src: &Gc<GameObject>, parent: Option<&Gc<Transform>>, map: &mut Remap, root: bool) -> Gc<GameObject> {
    let go = GameObject::new(&src.name);
    {
        let mut g = go.clone();
        g.tag = src.tag.clone();
        g.layer = src.layer;
        g.active_self = if root { false } else { src.active_self };
    }
    let st = src.transform.clone();
    let mut t = go.transform.clone();
    set_parent(&t, parent, false);
    t.local_position = st.local_position;
    t.local_rotation = st.local_rotation;
    t.local_scale = st.local_scale;
    if st.is_rect() {
        // The source's anchoredPosition (absorbed from its localPosition) is kept under the new parent.
        t.rect = Some(Box::new(st.rect_data()));
        sync_tree(&t);
    }
    map.objects.push((src.addr(), go.clone()));
    for s in src.comps.clone() {
        if s.c.base().destroyed { continue; }
        if copy_comp(&s, &go) {
            let ns = go.comps.last().unwrap().clone();
            map.comps.push((s.c.addr(), ns));
        } else {
            crate::warn!("instantiate_ui: {} on '{}' not copied", s.c.type_name(), src.name);
        }
    }
    for c in st.children.clone() { copy_tree(&c.game_object(), Some(&t), map, false); }
    go
}

/// `Object.Instantiate(original, parent)` for a UI hierarchy.
pub fn instantiate_ui(src: &Gc<GameObject>, parent: Option<&Gc<Transform>>) -> Gc<GameObject> {
    let mut map = Remap::default();
    let go = copy_tree(src, parent, &mut map, true);
    for (_, s) in map.comps.clone() {
        let mut c = s.c.clone();
        c.remap(&map);
    }
    if src.active_self { set_active(&go, true); }
    go
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::engine::ui::rect::new_ui_object;
    use glam::{Vec2, Vec4};

    #[test]
    fn copies_ui_tree_and_remaps() {
        let p = new_ui_object("parent", None);
        p.transform.set_size_delta(Vec2::new(400.0, 300.0));
        let b = new_ui_object("Button", Some(&p.transform));
        b.transform.set_anchors(Vec2::new(0.0, 1.0), Vec2::new(0.0, 1.0));
        b.transform.set_anchored_position(Vec2::new(10.0, -10.0));
        add_component(&b, Image::new(Vec4::new(1.0, 0.0, 0.0, 1.0), None, super::super::ImageType::Simple));
        let sel = super::super::selectable::Selectable::with_target(&b, Default::default());
        add_component(&b, Button::new(sel));
        let other = new_ui_object("other", None);
        other.transform.set_size_delta(Vec2::new(100.0, 100.0));
        let c = instantiate_ui(&b, Some(&other.transform));
        assert_eq!(c.transform.anchored_position(), Vec2::new(10.0, -10.0));
        assert_eq!(c.transform.local_position.truncate(), Vec2::new(-40.0, 40.0));
        let cb = c.get_component::<Button>().unwrap();
        let tg = cb.sel.target_graphic.as_ref().unwrap().upgrade().unwrap();
        assert!(Gc::ptr_eq(&tg, &c));
        assert!(c.get_component::<Image>().is_some());
    }
}
