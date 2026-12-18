//! DynaGUI's tmp_* templates (the MyGUI object's children in every scene), rebuilt in code from the
//! exported Title Screen scene (RectTransforms, Image colours/sprites, Selectable colour blocks, TMP
//! fonts/sizes/colours/alignment). DynaGUI.Generate instantiates these with `clone::instantiate_ui`.
//! The asset converter will later load the same objects from the scene; this is the reference for it
//! and what the UI tests use. tmp_BigButton / tmp_BigInput are not reproduced yet.

use super::canvas::GraphicRaycaster;
use super::dropdown::TmpDropdown;
use super::font;
use super::graphic::{builtin_sprite, Image, ImageType};
use super::input_field::{LineType, TmpInputField};
use super::mask::{Mask, RectMask2D};
use super::rect::{new_ui_object, RectTransformExt};
use super::scroll::{MovementType, ScrollRect, Scrollbar, ScrollbarVisibility};
use super::selectable::{ColorBlock, Selectable};
use super::text::{style, TextAlignment, TextMeshProUgui, TmpText};
use super::widgets::{Button, Direction, Slider, Toggle};
use crate::engine::gc::Gc;
use crate::engine::scene::{add_component, set_active, GameObject, Transform};
use glam::{Vec2, Vec4};

/// DynaGUI.COLOR_ORANGE.
pub const ORANGE: Vec4 = Vec4::new(0.8392157, 0.5490196, 0.1058824, 1.0);
/// DynaGUI.bgColor.
pub const BG: Vec4 = Vec4::new(0.1, 0.025, 0.1, 1.0);
const BROWN: Vec4 = Vec4::new(0.5529412, 0.18431373, 0.050980397, 1.0);
const GREY_TEXT: Vec4 = Vec4::new(0.19607843, 0.19607843, 0.19607843, 1.0);
/// The menus' text font and the dropdowns' font.
pub const MENU_FONT: &str = "Avdira_hint SDF";
pub const DROPDOWN_FONT: &str = "5tall";

pub struct DynaTemplates {
    pub holder: Gc<GameObject>,
    pub rect: Gc<GameObject>,
    pub image: Gc<GameObject>,
    pub text: Gc<GameObject>,
    pub scroll_view: Gc<GameObject>,
    pub button: Gc<GameObject>,
    pub input_field: Gc<GameObject>,
    pub slider: Gc<GameObject>,
    pub dropdown: Gc<GameObject>,
    pub toggle: Gc<GameObject>,
}

fn v2(x: f32, y: f32) -> Vec2 { Vec2::new(x, y) }

/// A RectTransform child with the serialized values.
pub fn ui(name: &str, parent: &Gc<Transform>, amin: Vec2, amax: Vec2, pos: Vec2, size: Vec2, pivot: Vec2) -> Gc<GameObject> {
    let go = new_ui_object(name, Some(parent));
    let t = go.transform.clone();
    t.set_anchors(amin, amax);
    t.set_pivot(pivot);
    t.set_size_delta(size);
    t.set_anchored_position(pos);
    go
}

fn stretch(name: &str, parent: &Gc<Transform>, pos: Vec2, size: Vec2, pivot: Vec2) -> Gc<GameObject> { ui(name, parent, Vec2::ZERO, Vec2::ONE, pos, size, pivot) }

pub fn image(go: &Gc<GameObject>, color: Vec4, sprite: i64, ty: ImageType) -> Gc<Image> {
    add_component(go, Image::new(color, if sprite != 0 { builtin_sprite(sprite) } else { None }, ty))
}

pub fn tmp(go: &Gc<GameObject>, text: &str, font_name: &str, size: f32, color: Vec4, al: TextAlignment) -> Gc<TextMeshProUgui> {
    let t = TmpText { text: text.into(), font: font::get(font_name), font_size: size, color, alignment: al, ..Default::default() };
    add_component(go, TextMeshProUgui { t, ..Default::default() })
}

fn colors(normal: Vec4, hi: Vec4, pressed: Vec4, selected: Vec4, disabled: Vec4, mult: f32) -> ColorBlock {
    ColorBlock { normal, highlighted: hi, pressed, selected, disabled, color_multiplier: mult, fade_duration: 0.1 }
}
fn grey(v: f32, a: f32) -> Vec4 { Vec4::new(v, v, v, a) }
const HI: f32 = 0.9607843;
const PR: f32 = 0.78431374;
const SEL_YELLOW: Vec4 = Vec4::new(1.0, 1.0, 0.21176471, 1.0);

/// tmp_Button: UISprite (sliced) tinted dark purple, yellow when selected; orange Avdira 28 label.
pub fn button(parent: &Gc<Transform>) -> Gc<GameObject> {
    let go = ui("Button", parent, v2(0.0, 1.0), v2(0.0, 1.0), Vec2::ZERO, v2(160.0, 30.0), v2(0.5, 0.5));
    image(&go, Vec4::ONE, 10905, ImageType::Sliced);
    let c = colors(Vec4::new(0.2, 0.0, 0.2, 1.0), grey(HI, 1.0), grey(PR, 1.0), SEL_YELLOW, grey(PR, 0.5019608), 1.0);
    add_component(&go, Button::new(Selectable::with_target(&go, c)));
    let t = stretch("Text (TMP)", &go.transform, Vec2::ZERO, Vec2::ZERO, v2(0.5, 0.5));
    tmp(&t, "Button", MENU_FONT, 28.0, ORANGE, TextAlignment::CENTER);
    go
}

/// tmp_Toggle: brown box, orange check.
pub fn toggle(parent: &Gc<Transform>) -> Gc<GameObject> {
    let go = ui("Toggle", parent, v2(0.5, 0.5), v2(0.5, 0.5), Vec2::ZERO, v2(20.0, 20.0), v2(0.5, 0.5));
    let bg = ui("Background", &go.transform, v2(0.0, 0.5), v2(0.0, 0.5), Vec2::ZERO, v2(20.0, 20.0), v2(0.0, 0.5));
    image(&bg, BROWN, 0, ImageType::Sliced);
    let ck = ui("Checkmark", &bg.transform, v2(0.5, 0.5), v2(0.5, 0.5), Vec2::ZERO, v2(10.0, 10.0), v2(0.5, 0.5));
    image(&ck, ORANGE, 0, ImageType::Simple);
    let c = colors(grey(0.5, 1.0), grey(HI, 1.0), grey(0.4, 1.0), Vec4::ONE, grey(0.4, 0.5019608), 2.0);
    add_component(&go, Toggle { sel: Selectable::with_target(&bg, c), is_on: true, graphic: Some(ck.downgrade()), ..Default::default() });
    go
}

/// tmp_Slider: brown track, orange fill and handle.
pub fn slider(parent: &Gc<Transform>) -> Gc<GameObject> {
    let go = ui("Slider", parent, v2(0.0, 0.5), v2(1.0, 0.5), Vec2::ZERO, v2(0.0, 24.0), v2(0.5, 0.5));
    let bg = ui("Background", &go.transform, v2(0.0, 0.25), v2(1.0, 0.75), Vec2::ZERO, Vec2::ZERO, v2(0.5, 0.5));
    image(&bg, Vec4::new(0.5529412, 0.18502885, 0.050980378, 1.0), 0, ImageType::Sliced);
    let fa = ui("Fill Area", &go.transform, v2(0.0, 0.25), v2(1.0, 0.75), v2(-5.0, 0.0), v2(-20.0, 0.0), v2(0.5, 0.5));
    let fill = ui("Fill", &fa.transform, Vec2::ZERO, v2(0.5, 1.0), Vec2::ZERO, v2(10.0, 0.0), v2(0.5, 0.5));
    image(&fill, ORANGE, 0, ImageType::Sliced);
    let ha = stretch("Handle Slide Area", &go.transform, Vec2::ZERO, v2(-20.0, 0.0), v2(0.5, 0.5));
    let h = ui("Handle", &ha.transform, v2(0.5, 0.0), v2(0.5, 1.0), Vec2::ZERO, v2(20.0, 0.0), v2(0.5, 0.5));
    image(&h, ORANGE, 0, ImageType::Simple);
    let c = colors(grey(0.5, 1.0), grey(0.5, 1.0), grey(PR, 1.0), Vec4::ONE, grey(PR, 0.5019608), 2.0);
    add_component(&go, Slider {
        sel: Selectable::with_target(&h, c),
        fill_rect: Some(fill.transform.clone()),
        handle_rect: Some(h.transform.clone()),
        direction: Direction::LeftToRight,
        value: 0.5,
        ..Default::default()
    });
    go
}

fn scrollbar(parent: &Gc<Transform>, name: &str, vertical: bool, value: f32, size: f32) -> Gc<Scrollbar> {
    let go = if vertical {
        ui(name, parent, v2(1.0, 0.0), v2(1.0, 1.0), Vec2::ZERO, v2(20.0, -17.0), v2(1.0, 1.0))
    } else {
        ui(name, parent, v2(0.0, 0.0), v2(1.0, 0.0), Vec2::ZERO, v2(-17.0, 20.0), v2(0.0, 0.0))
    };
    image(&go, Vec4::new(0.0, 0.0, 0.0, 1.0), 10907, ImageType::Sliced);
    let area = stretch("Sliding Area", &go.transform, Vec2::ZERO, v2(-20.0, -20.0), v2(0.5, 0.5));
    let h = stretch("Handle", &area.transform, Vec2::ZERO, v2(20.0, 20.0), v2(0.5, 0.5));
    image(&h, ORANGE, 10905, ImageType::Sliced);
    let c = colors(grey(0.5019608, 1.0), grey(HI, 1.0), grey(PR, 1.0), Vec4::ONE, grey(PR, 0.5019608), 2.0);
    add_component(&go, Scrollbar {
        sel: Selectable::with_target(&h, c),
        handle_rect: Some(h.transform.clone()),
        direction: if vertical { Direction::BottomToTop } else { Direction::LeftToRight },
        value,
        size,
        ..Default::default()
    })
}

/// tmp_ScrollView: masked viewport, content anchored top-left, auto-hiding scrollbars.
pub fn scroll_view(parent: &Gc<Transform>) -> Gc<GameObject> {
    let go = stretch("Scroll View", parent, Vec2::ZERO, Vec2::ZERO, v2(0.5, 0.5));
    let vp = stretch("Viewport", &go.transform, Vec2::ZERO, v2(-17.0, -17.0), v2(0.0, 1.0));
    image(&vp, Vec4::ONE, 0, ImageType::Sliced);
    add_component(&vp, Mask { show_mask_graphic: false, ..Default::default() });
    let content = ui("Content", &vp.transform, v2(0.0, 1.0), v2(1.0, 1.0), v2(8.0, 0.0), v2(-16.0, 300.0), v2(0.0, 1.0));
    let h = scrollbar(&go.transform, "Scrollbar Horizontal", false, 0.0, 1.0);
    let v = scrollbar(&go.transform, "Scrollbar Vertical", true, 1.0, 0.61);
    add_component(&go, ScrollRect {
        content: Some(content.transform.clone()),
        viewport: Some(vp.transform.clone()),
        horizontal: true,
        vertical: true,
        movement_type: MovementType::Elastic,
        scroll_sensitivity: 25.0,
        horizontal_scrollbar: Some(h),
        vertical_scrollbar: Some(v),
        horizontal_scrollbar_visibility: ScrollbarVisibility::AutoHideAndExpandViewport,
        vertical_scrollbar_visibility: ScrollbarVisibility::AutoHideAndExpandViewport,
        horizontal_scrollbar_spacing: -3.0,
        vertical_scrollbar_spacing: -3.0,
        ..Default::default()
    });
    go
}

/// tmp_DropDown: white UISprite box, grey 5tall caption, list template with 5tall items.
pub fn dropdown(parent: &Gc<Transform>) -> Gc<GameObject> {
    let go = stretch("Dropdown", parent, v2(0.0, 12.0), v2(0.0, -24.0), v2(0.5, 0.5));
    image(&go, Vec4::ONE, 10905, ImageType::Sliced);
    let label = stretch("Label", &go.transform, v2(-7.5, -2.0), v2(-35.0, -16.0), v2(0.5, 0.5));
    tmp(&label, "Very Low", DROPDOWN_FONT, 24.0, GREY_TEXT, TextAlignment::LEFT);
    let arrow = ui("Arrow", &go.transform, v2(1.0, 0.5), v2(1.0, 0.5), v2(-15.0, 0.0), v2(20.0, 20.0), v2(0.5, 0.5));
    image(&arrow, Vec4::ONE, 10915, ImageType::Simple);
    // Template (inactive).
    let tpl = ui("Template", &go.transform, v2(0.0, 0.0), v2(1.0, 0.0), v2(0.0, 2.0), v2(0.0, 240.0), v2(0.5, 1.0));
    image(&tpl, Vec4::ONE, 10905, ImageType::Sliced);
    let vp = stretch("Viewport", &tpl.transform, Vec2::ZERO, v2(-18.0, 0.0), v2(0.0, 1.0));
    add_component(&vp, Mask { show_mask_graphic: false, ..Default::default() });
    image(&vp, Vec4::ONE, 10917, ImageType::Sliced);
    let content = ui("Content", &vp.transform, v2(0.0, 1.0), v2(1.0, 1.0), Vec2::ZERO, v2(0.0, 28.0), v2(0.5, 1.0));
    let item = ui("Item", &content.transform, v2(0.0, 0.5), v2(1.0, 0.5), Vec2::ZERO, v2(0.0, 20.0), v2(0.5, 0.5));
    let ibg = stretch("Item Background", &item.transform, Vec2::ZERO, Vec2::ZERO, v2(0.5, 0.5));
    image(&ibg, grey(HI, 1.0), 0, ImageType::Simple);
    let ick = ui("Item Checkmark", &item.transform, v2(0.0, 0.5), v2(0.0, 0.5), v2(10.0, 0.0), v2(20.0, 20.0), v2(0.5, 0.5));
    image(&ick, Vec4::ONE, 10901, ImageType::Simple);
    let ilabel = stretch("Item Label", &item.transform, v2(5.0, 0.5), v2(-30.0, -1.0), v2(0.5, 0.5));
    tmp(&ilabel, "Option A", DROPDOWN_FONT, 24.0, GREY_TEXT, TextAlignment::LEFT);
    let ic = colors(Vec4::ONE, grey(HI, 1.0), grey(PR, 1.0), SEL_YELLOW, grey(PR, 0.5019608), 1.0);
    add_component(&item, Toggle { sel: Selectable::with_target(&ibg, ic), is_on: true, graphic: Some(ick.downgrade()), ..Default::default() });
    let sbg = ui("Scrollbar", &tpl.transform, v2(1.0, 0.0), v2(1.0, 1.0), Vec2::ZERO, v2(20.0, 0.0), v2(1.0, 1.0));
    image(&sbg, Vec4::ONE, 10907, ImageType::Sliced);
    let sa = stretch("Sliding Area", &sbg.transform, Vec2::ZERO, v2(-20.0, -20.0), v2(0.5, 0.5));
    let sh = ui("Handle", &sa.transform, v2(0.0, 0.0), v2(1.0, 0.2), Vec2::ZERO, v2(20.0, 20.0), v2(0.5, 0.5));
    image(&sh, Vec4::ONE, 10905, ImageType::Sliced);
    let sc = colors(Vec4::ONE, grey(HI, 1.0), grey(PR, 1.0), grey(HI, 1.0), grey(PR, 0.5019608), 1.0);
    let sb = add_component(&sbg, Scrollbar { sel: Selectable::with_target(&sh, sc), handle_rect: Some(sh.transform.clone()), direction: Direction::BottomToTop, size: 0.2, ..Default::default() });
    add_component(&tpl, ScrollRect {
        content: Some(content.transform.clone()),
        viewport: Some(vp.transform.clone()),
        horizontal: false,
        vertical: true,
        movement_type: MovementType::Clamped,
        scroll_sensitivity: 25.0,
        vertical_scrollbar: Some(sb),
        vertical_scrollbar_visibility: ScrollbarVisibility::AutoHideAndExpandViewport,
        vertical_scrollbar_spacing: -3.0,
        ..Default::default()
    });
    set_active(&tpl, false);
    let c = colors(Vec4::ONE, grey(HI, 1.0), grey(PR, 1.0), SEL_YELLOW, grey(PR, 0.5019608), 1.0);
    let d = add_component(&go, TmpDropdown {
        sel: Selectable::with_target(&go, c),
        template: Some(tpl.transform.clone()),
        caption_text: Some(label.downgrade()),
        item_text: Some(ilabel.downgrade()),
        ..Default::default()
    });
    d.add_options(&["Very Low", "Low", "Medium", "High", "Very High", "Ultra"]);
    go
}

/// tmp_Text: stretched orange Avdira 28, left / middle.
pub fn text(parent: &Gc<Transform>) -> Gc<GameObject> {
    let go = stretch("Text (TMP)", parent, Vec2::ZERO, Vec2::ZERO, v2(0.5, 0.5));
    tmp(&go, "New Text", MENU_FONT, 28.0, ORANGE, TextAlignment::LEFT);
    go
}

/// tmp_InputField: InputFieldBackground, grey text, italic "..." placeholder; text area RectMask2D.
pub fn input_field(parent: &Gc<Transform>) -> Gc<GameObject> {
    let go = ui("InputField (TMP)", parent, v2(0.0, 0.5), v2(1.0, 0.5), Vec2::ZERO, v2(0.0, 24.0), v2(0.5, 0.5));
    image(&go, Vec4::ONE, 10911, ImageType::Sliced);
    let area = stretch("Text Area", &go.transform, Vec2::ZERO, v2(-20.0, -4.0), v2(0.5, 0.5));
    add_component(&area, RectMask2D::default());
    let ph = stretch("Placeholder", &area.transform, Vec2::ZERO, v2(-8.0, 0.0), v2(0.5, 0.5));
    let p = tmp(&ph, "...", MENU_FONT, 24.0, Vec4::new(0.19607843, 0.19607843, 0.19607843, 0.5), TextAlignment::CENTER);
    p.m().t.font_style = style::ITALIC;
    let tx = stretch("Text", &area.transform, Vec2::ZERO, v2(-8.0, 0.0), v2(0.5, 0.5));
    tmp(&tx, "\u{200B}", MENU_FONT, 24.0, GREY_TEXT, TextAlignment::LEFT);
    let c = colors(Vec4::ONE, grey(HI, 1.0), grey(PR, 1.0), grey(HI, 1.0), grey(PR, 0.5019608), 1.0);
    add_component(&go, TmpInputField {
        sel: Selectable::with_target(&go, c),
        text_component: Some(tx.downgrade()),
        placeholder: Some(ph.downgrade()),
        line_type: LineType::MultiLineNewline,
        ..Default::default()
    });
    go
}

/// All templates under an inactive holder (like the scene's MyGUI children).
pub fn build(parent: &Gc<Transform>) -> DynaTemplates {
    let holder = new_ui_object("DynaGUI Templates", Some(parent));
    holder.transform.set_anchors(Vec2::ZERO, Vec2::ONE);
    holder.transform.set_size_delta(Vec2::ZERO);
    let h = holder.transform.clone();
    let rect = stretch("Rect", &h, Vec2::ZERO, Vec2::ZERO, v2(0.5, 0.5));
    let img = stretch("Image", &h, Vec2::ZERO, Vec2::ZERO, v2(0.5, 0.5));
    image(&img, Vec4::ONE, 0, ImageType::Simple);
    let t = DynaTemplates {
        holder: holder.clone(),
        rect,
        image: img,
        text: text(&h),
        scroll_view: scroll_view(&h),
        button: button(&h),
        input_field: input_field(&h),
        slider: slider(&h),
        dropdown: dropdown(&h),
        toggle: toggle(&h),
    };
    set_active(&holder, false);
    let _ = GraphicRaycaster::default();
    t
}
