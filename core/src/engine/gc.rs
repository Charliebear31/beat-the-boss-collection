//! `Gc<T>`: a C#-style object reference. The game code is single-threaded and full of objects that call
//! each other back (A.Update -> B.Hit -> A.OnHit), which RefCell would turn into borrow panics. So a Gc
//! hands out `&mut T` freely, like a C# reference does.
//!
//! The rule that keeps LLVM from caching a field across a call that changes it through another Gc:
//! **no function of ported code takes `&mut self`/`&mut T` of a game object as a parameter** (rustc marks
//! those `noalias`, and `-Zmutable-noalias=no` no longer exists). Instead:
//! - engine messages take `self: Gc<Self>` (`fn update(self: Gc<Self>)`),
//! - inherent methods take `self: &Gc<Self>` and write through a local: `let s = self.m(); s.hp -= 1;`.
//! A `&mut` made inside a function from the Gc's raw pointer carries no noalias, so loads after a call
//! are redone. Plain data helpers that never call out may still take `&mut self`.
//! Also: never hold a `&mut` to a Vec element of another object across a call that may push to that Vec.
//! Single thread only (wasm32 without threads); Gc is !Send.

use core::cell::UnsafeCell;
use core::fmt;
use core::marker::Unsize;
use core::ops::{CoerceUnsized, Deref, DerefMut, DispatchFromDyn};
use std::any::Any;
use std::rc::{Rc, Weak};

pub struct Gc<T: ?Sized>(pub(crate) Rc<UnsafeCell<T>>);

impl<T: ?Sized + Unsize<U>, U: ?Sized> CoerceUnsized<Gc<U>> for Gc<T> {}
impl<T: ?Sized + Unsize<U>, U: ?Sized> DispatchFromDyn<Gc<U>> for Gc<T> {}

impl<T> Gc<T> {
    pub fn new(v: T) -> Self { Gc(Rc::new(UnsafeCell::new(v))) }
}

impl<T: ?Sized> Gc<T> {
    #[inline]
    #[allow(clippy::mut_from_ref)]
    pub fn get(&self) -> &mut T { unsafe { &mut *self.0.get() } }
    /// Short for `get`: `let s = self.m();` at the top of a ported method.
    #[inline]
    #[allow(clippy::mut_from_ref)]
    pub fn m(&self) -> &mut T { unsafe { &mut *self.0.get() } }
    pub fn ptr_eq(a: &Self, b: &Self) -> bool { Rc::ptr_eq(&a.0, &b.0) }
    pub fn addr(&self) -> usize { Rc::as_ptr(&self.0) as *const u8 as usize }
    pub fn downgrade(&self) -> WeakGc<T> { WeakGc(Rc::downgrade(&self.0)) }
    /// `Object.GetInstanceID()` (scene::instance_id).
    pub fn get_instance_id(&self) -> i32 { super::scene::instance_id(self.addr()) }
}

/// The TypeId a `Gc<T>`'s `Rc<dyn Any>` (`into_any`, `CompSlot::any`) reports: the Any is the
/// `UnsafeCell<T>`, so `(*any).type_id()` equals this, not `TypeId::of::<T>()`.
pub fn any_type_id<T: Any>() -> std::any::TypeId { std::any::TypeId::of::<UnsafeCell<T>>() }

impl<T: Any> Gc<T> {
    pub fn into_any(self) -> Rc<dyn Any> { self.0 }
    pub fn from_any(a: &Rc<dyn Any>) -> Option<Gc<T>> { a.clone().downcast::<UnsafeCell<T>>().ok().map(Gc) }
    /// Whether `a` holds a `T` (no clone; the cheap test before `from_any`).
    pub fn any_is(a: &Rc<dyn Any>) -> bool { (**a).is::<UnsafeCell<T>>() }
}

impl<T: ?Sized> Clone for Gc<T> {
    fn clone(&self) -> Self { Gc(self.0.clone()) }
}
impl<T: ?Sized> Deref for Gc<T> {
    type Target = T;
    #[inline]
    fn deref(&self) -> &T { unsafe { &*self.0.get() } }
}
impl<T: ?Sized> DerefMut for Gc<T> {
    #[inline]
    fn deref_mut(&mut self) -> &mut T { unsafe { &mut *self.0.get() } }
}
impl<T: ?Sized> PartialEq for Gc<T> {
    fn eq(&self, o: &Self) -> bool { Rc::ptr_eq(&self.0, &o.0) }
}
impl<T: ?Sized> Eq for Gc<T> {}
impl<T: ?Sized> core::hash::Hash for Gc<T> {
    fn hash<H: core::hash::Hasher>(&self, h: &mut H) { (Rc::as_ptr(&self.0) as *const u8 as usize).hash(h) }
}
impl<T: ?Sized> fmt::Debug for Gc<T> {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result { write!(f, "Gc@{:x}", self.addr()) }
}

pub struct WeakGc<T: ?Sized>(Weak<UnsafeCell<T>>);
impl<T: ?Sized> WeakGc<T> {
    pub fn upgrade(&self) -> Option<Gc<T>> { self.0.upgrade().map(Gc) }
}
impl<T: ?Sized> Clone for WeakGc<T> {
    fn clone(&self) -> Self { WeakGc(self.0.clone()) }
}
impl<T> Default for WeakGc<T> {
    fn default() -> Self { WeakGc(Weak::new()) }
}
