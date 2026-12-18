// Shared C side of Juice Galaxy for Wii U: owns the wasm2c instance of the Rust core (juice/core) and the
// WASI subset it uses, and calls into a platform layer (gfx_* / plat_*) implemented with OpenGL (PC test
// host) and GX2 (Wii U). Same scheme as ruffle-wiiu/host/rw_core.c.
#pragma once
#include <stdint.h>
#include <stddef.h>

#ifdef __cplusplus
extern "C" {
#endif

// Vertex as the core sends it: 12 floats (48 bytes), every field a 4-byte word.
typedef struct {
    float px, py, pz;
    float nx, ny, nz;
    float u, v;
    float r, g, b, a;
} JgVertex;

// Command list opcodes, same numbers as core/src/engine/host.rs.
enum {
    JG_OP_END = 0,
    JG_OP_VIEW = 1,    // 16f proj, 16f view, 4f camera pos
    JG_OP_CLEAR = 2,   // 4f rgba, u32 flags (1 color, 2 depth)
    JG_OP_GLOBALS = 3, // u32 n, n x 4f (shader globals: sun, fog, ambient...)
    JG_OP_DRAW = 4,    // u32 mesh, u32 shader, u32 state, 12f model (3x4 rows), u32 nparams, nparams x 4f,
                       // u32 ntex, ntex x u32 texture
    JG_OP_TARGET = 5,  // u32 viewport: 0 = TV, 1 = GamePad (Wii U), x, y, w, h (pixels from the top-left
                       // of that target; the PC host ignores x/y/w/h)
    JG_OP_RTARGET = 6, // u32 render target (a gfx_rt_create id), x, y, w, h: draw into that off-screen target
                       // until the next TARGET / RTARGET. x/y/w/h = viewport + scissor in pixels from the
                       // top-left of the target's picture; w or h 0 = the whole target. CLEAR clears all of it.
};
// Render targets (Unity RenderTexture). A target IS a texture id (gfx_tex_create's id space): DRAW samples it
// like any texture (u_tex0..7), gfx_tex_free frees it. Picture orientation = a core texture's: row 0 (v = 0)
// is the BOTTOM row, the same on both hosts (the GX2 host draws targets with a flipped viewport for that).
// New targets are cleared to (0,0,0,0), depth 1, by the GPU. Drawing into a target that a draw of the same
// target samples is undefined (as in Unity).
#define JG_RT_DEPTH 4u // flags: a depth buffer (D24S8); plus JG_TEX_CLAMP / JG_TEX_POINT sampling bits
#define JG_RT_HALF 8u  // flags: RGBA16F colour (Unity's HDR camera buffer, ARGBHalf) instead of RGBA8
uint32_t gfx_rt_create(uint32_t w, uint32_t h, uint32_t flags);
// Sampling bits (JG_TEX_CLAMP | JG_TEX_POINT) of a texture or target, for later draws.
void gfx_tex_flags(uint32_t id, uint32_t flags);
// Texture2D.ReadPixels: w x h RGBA8 pixels at (x, y) (pixels from the BOTTOM-left) of target `id`, 0 = the TV
// picture, into out (rows bottom first). Waits for the GPU (everything submitted so far is drawn first).
// Returns 1 on success, 0 (out untouched) for a bad id / rect.
int gfx_rt_read(uint32_t id, uint32_t x, uint32_t y, uint32_t w, uint32_t h, uint8_t* out);
// JG_OP_DRAW state bits (same as core/src/engine/host.rs STATE_*). At most one blend bit is set.
enum {
    JG_STATE_BLEND_ALPHA = 1,         // SrcAlpha, OneMinusSrcAlpha
    JG_STATE_BLEND_ADD = 2,           // SrcAlpha, One
    JG_STATE_NO_DEPTH_WRITE = 4, JG_STATE_NO_DEPTH_TEST = 8,
    JG_STATE_CULL_NONE = 16, JG_STATE_CULL_FRONT = 32,
    JG_STATE_BLEND_ONE_ONE = 64,      // One, One
    JG_STATE_BLEND_PREMUL = 128,      // One, OneMinusSrcAlpha
    JG_STATE_BLEND_DSTCOLOR_ONE = 256, // DstColor, One
    JG_STATE_BLEND_SUB = 512,         // SrcAlpha, One, reverse subtract (Particles/Standard Subtractive)
    JG_STATE_BLEND_MUL = 1024,        // DstColor, Zero (Particles/Standard Modulate)
    JG_STATE_DEPTH_ALWAYS = 2048,     // depth test ALWAYS with depth write (a viewport-sized "clear" quad)
    JG_STATE_BLEND_SOFT_ADD = 4096,   // One, OneMinusSrcColor (Unity 4 Particles/Additive (Soft), BTB)
};
#define JG_STATE_BLEND_MASK (JG_STATE_BLEND_ALPHA | JG_STATE_BLEND_ADD | JG_STATE_BLEND_ONE_ONE | \
    JG_STATE_BLEND_PREMUL | JG_STATE_BLEND_DSTCOLOR_ONE | JG_STATE_BLEND_SUB | JG_STATE_BLEND_MUL | JG_STATE_BLEND_SOFT_ADD)
#define JG_MAX_PARAMS 16
#define JG_MAX_TEX 8
#define JG_NUM_GLOBALS 32 // u_globals vec4s (JG_OP_GLOBALS sends at most this many; same in shaders.h)

// Input written into the core every tick (core/src/engine/input.rs, same layout).
typedef struct {
    uint32_t buttons;            // JG_BTN_*
    float lx, ly, rx, ry;        // sticks, -1..1, y up
    float lt, rt;                // triggers 0..1 (ZL/ZR)
    uint32_t touch;              // bit 0 while the GamePad screen is touched (= left mouse button);
                                 // bit 1 the PC host's right mouse button (core/src/engine/input.rs)
    float tx, ty;                // touch position in GamePad pixels (854x480)
} JgInput;
enum {
    JG_BTN_A = 1 << 0, JG_BTN_B = 1 << 1, JG_BTN_X = 1 << 2, JG_BTN_Y = 1 << 3,
    JG_BTN_L = 1 << 4, JG_BTN_R = 1 << 5, JG_BTN_ZL = 1 << 6, JG_BTN_ZR = 1 << 7,
    JG_BTN_PLUS = 1 << 8, JG_BTN_MINUS = 1 << 9, JG_BTN_UP = 1 << 10, JG_BTN_DOWN = 1 << 11,
    JG_BTN_LEFT = 1 << 12, JG_BTN_RIGHT = 1 << 13, JG_BTN_STICKL = 1 << 14, JG_BTN_STICKR = 1 << 15,
};

// ---- implemented by the platform ----
uint32_t gfx_mesh_create(const JgVertex* v, uint32_t nverts, const uint32_t* idx, uint32_t nidx);
void gfx_mesh_free(uint32_t id);
// Dynamic mesh (particles, lines, CPU skinning): replace the contents of mesh `id`, reusing its buffers when
// they are big enough; id 0 (or a freed id) creates one. Returns the id to use from now on.
// nidx == 0 with nverts > 0 on an existing mesh = vertices only, the indices are kept (skinning).
// Called every frame: on the Wii U the GPU may still read last frame's copy, so never overwrite a buffer
// in use (the GX2 host allocates fresh buffers and frees the old ones after the frame).
uint32_t gfx_mesh_update(uint32_t id, const JgVertex* v, uint32_t nverts, const uint32_t* idx, uint32_t nidx);
// fmt 0 = RGBA8; rgba rows tightly packed; mips: generate a mip chain.
// wrap_clamp: bit 0 clamp to edge, bit 1 (JG_TEX_POINT) point filtering.
#define JG_TEX_CLAMP 1u
#define JG_TEX_POINT 2u
uint32_t gfx_tex_create(uint32_t w, uint32_t h, const uint8_t* rgba, uint32_t mips, uint32_t wrap_clamp);
void gfx_tex_free(uint32_t id);
// Runs one command list. The core may submit more than one per frame (Graphics.Blit / ReadPixels outside
// the camera pass are drawn at once), always starting on the TV target.
void gfx_frame(const uint32_t* cmds, uint32_t nwords);
void gfx_reset(void);
// (Audio is decoded and mixed by the core; the host pulls 48 kHz stereo with jg_core_audio.)
void plat_log(int level, const char* msg); // 0 error, 1 warn, 2 info
uint64_t plat_time_ns(void);
void plat_random(uint8_t* out, uint32_t n);

// ---- implemented by jg_core.c ----
int jg_core_init(const char* root);  // root: folder with data/ (the converted game data)
// Opens the read-only file pack appended to `file` (the PC exe itself); its files act as if under the root,
// behind any real file of the same path. Returns the number of files (0 = no pack).
int jg_core_pack_open(const char* file);
// Environment for the core (WASI environ), e.g. "JG_BOOT=physics" (boot.txt override). Call before
// jg_core_start; up to 8 entries, copied.
void jg_core_set_env(const char* kv);
int jg_core_start(uint32_t tv_w, uint32_t tv_h);
int jg_core_tick(double dt_s, const JgInput* in); // 0 = quit, 1 = go on, JG_SWITCH + n = run game n (0 launcher)
#define JG_SWITCH 0x100
// Collection settings for the host (core collection/settings.rs): FPS limit in the low 16 bits (0 = unlocked),
// bit 16 = fullscreen on, bit 17 = fullscreen chosen (else leave the window as it is).
uint32_t jg_core_host_settings(void);
// BTB2 custom boss photo: 0 none, 1 camera, 2 album. The host writes the picture to <root>/save/
// collection_photo.img (PNG), then answers jg_core_photo_done(kind, ok).
uint32_t jg_core_photo_request(void);
void jg_core_photo_done(uint32_t kind, int ok);
// Collection: frees the running core and boots a new one with JG_BOOT=`boot` ("launcher", "btb1", "btb2").
int jg_core_reboot(const char* boot, uint32_t tv_w, uint32_t tv_h);
void jg_core_render(void);
void jg_core_audio(int16_t* out, uint32_t frames); // stereo i16
int jg_core_dead(void);
void jg_core_quit(void); // before exiting: OnApplicationQuit on the scripts
// Software keyboard for TMP_InputField: >= 0 while a field waits for text (its current text is copied to
// out, NUL-terminated); show the keyboard once, then answer with jg_core_kbd_done(text, ok).
int jg_core_kbd_request(char* out, uint32_t cap);
// The pending request's limits (call while jg_core_kbd_request >= 0): characterLimit (0 = none), the
// TMP_InputField.ContentType (2 IntegerNumber, 3 DecimalNumber, 7 Password, 8 Pin...), multi-line, and the
// field's placeholder text as the hint (UTF-8, NUL-terminated). 0 when nothing is pending.
int jg_core_kbd_info(uint32_t* limit, uint32_t* content_type, int* multi_line, char* hint, uint32_t cap);
void jg_core_kbd_done(const char* text, int ok);
// Keyboard / accelerometer / wheel for the next tick (core/src/engine/input.rs ExtInput, same layout).
// Hosts without them never call it (all keys up, zero).
typedef struct {
    uint32_t keys[16];           // bit k of keys[k / 32] = Unity KeyCode k held
    float accel[3];              // Input.acceleration in g (0 without an accelerometer)
    float scroll;                // mouse wheel notches this frame (+ = away from the user)
    float cursor[2];             // mouse cursor in GamePad pixels (854x480, y down); -1,-1 = no cursor
} JgExtInput;
void jg_core_ext_input(const JgExtInput* e);
// The app went to the background (1) / came back (0): Unity's OnApplicationPause.
void jg_core_app_pause(int pause);
// The window lost (0) / got (1) the input focus: Unity's OnApplicationFocus.
void jg_core_app_focus(int focus);

#ifdef __cplusplus
}
#endif
