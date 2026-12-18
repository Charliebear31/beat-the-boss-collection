//! UnityEngine value types, following UnityEngine.CoreModule's managed code (same operation order).

use core::ops::{Div, Mul};

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Vector2 {
    pub x: f32,
    pub y: f32,
}
impl Vector2 {
    pub const fn new(x: f32, y: f32) -> Self { Vector2 { x, y } }
}
impl Mul<f32> for Vector2 {
    type Output = Vector2;
    fn mul(self, d: f32) -> Vector2 { Vector2::new(self.x * d, self.y * d) }
}

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Vector3 {
    pub x: f32,
    pub y: f32,
    pub z: f32,
}
impl Vector3 {
    pub const ZERO: Vector3 = Vector3::new(0.0, 0.0, 0.0);
    pub const fn new(x: f32, y: f32, z: f32) -> Self { Vector3 { x, y, z } }
    pub fn cross(l: Vector3, r: Vector3) -> Vector3 {
        Vector3::new(l.y * r.z - l.z * r.y, l.z * r.x - l.x * r.z, l.x * r.y - l.y * r.x)
    }
    /// `(float)Math.Sqrt(x*x + y*y + z*z)`.
    pub fn magnitude(self) -> f32 {
        libm::sqrt((self.x * self.x + self.y * self.y + self.z * self.z) as f64) as f32
    }
    pub fn normalized(self) -> Vector3 {
        let m = self.magnitude();
        if m > 1E-05 { self / m } else { Vector3::ZERO }
    }
}
impl Mul<f32> for Vector3 {
    type Output = Vector3;
    fn mul(self, d: f32) -> Vector3 { Vector3::new(self.x * d, self.y * d, self.z * d) }
}
impl Div<f32> for Vector3 {
    type Output = Vector3;
    fn div(self, d: f32) -> Vector3 { Vector3::new(self.x / d, self.y / d, self.z / d) }
}

#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub struct Vector2Int {
    pub x: i32,
    pub y: i32,
}
impl Vector2Int {
    pub const fn new(x: i32, y: i32) -> Self { Vector2Int { x, y } }
}
impl Mul<i32> for Vector2Int {
    type Output = Vector2Int;
    fn mul(self, b: i32) -> Vector2Int { Vector2Int::new(self.x * b, self.y * b) }
}

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Color {
    pub r: f32,
    pub g: f32,
    pub b: f32,
    pub a: f32,
}
impl Color {
    pub const fn new(r: f32, g: f32, b: f32, a: f32) -> Self { Color { r, g, b, a } }
}

#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub struct RectInt {
    pub x: i32,
    pub y: i32,
    pub width: i32,
    pub height: i32,
}
impl RectInt {
    pub const fn new(x: i32, y: i32, width: i32, height: i32) -> Self { RectInt { x, y, width, height } }
    pub fn max(self) -> Vector2Int { Vector2Int::new(self.x + self.width, self.y + self.height) }
}
