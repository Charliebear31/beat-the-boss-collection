// PC test host: SDL2 window + OpenGL, keyboard/controller -> JgInput, scripted runs with PNG shots.
// Usage: jgpc <root> [-w W -h H] [-frames N] [-out dir] [-every N] [-script file] [-hide] [-wav file]
//             [-boot "mode args"] [-live] [-cursor]
//   -live: scripted runs also read the real keyboard/mouse/pad (default: script input only; audio is mixed 1/60 s per frame).
//   -cursor: show the OS mouse cursor over the window (hidden by default, like the Wii U).
//   -fps60: cap at 60 fps with vsync, like the phones (default: unlocked, user request 2026-12-16; F shows fps).
//   Text boxes: interactive runs type into the window when the game asks for the keyboard (title bar shows
//   the text; Enter = OK, Esc = Cancel); scripted runs answer with "kbd" lines.
//   root: folder with the converted game data (data/...), normally btb\run.
//   -boot: DEV boot mode (overrides <root>/boot.txt; see btb/core/src/lib.rs boot()).
//   Script lines (any order; sorted by frame): "<frame> press|release <button>", "<frame> stick l|r x y",
//   "<frame> shot", "<frame> quit", "<frame> touch x y" (GamePad screen pixels 854x480) / "<frame> untouch",
//   "<frame> kbd text" (answer the software keyboard; "-" cancels), "0 boot <mode ...>" (as -boot). Buttons: a b x y l r zl zr plus minus
//   up down left right. The left mouse button is the GamePad touchscreen (the right button = the game's right
//   click, which the Wii U gets from a long press).
// Keys when playing by hand: WASD left stick, arrows right stick, Space A, LShift B, E X, Q Y,
// 1/3 L/R, Z/C ZL/ZR, Enter +, Backspace -, IJKL d-pad. Controllers work through SDL_GameController.
#include "jg_core.h"
#include <SDL.h>
#include <SDL_opengl.h>
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>
#ifdef _WIN32
#include <direct.h>
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#endif

void gfx_gl_load(void);
void gfx_init(int w, int h);
void gfx_read_pixels(uint8_t* rgba);
void gfx_present(int win_w, int win_h);
void gfx_window_rect(int* r);
// photo_win.c: BTB2 custom boss photo (bottom-up RGBA, or NULL when cancelled).
uint8_t* pc_photo_camera(SDL_Window* main_win, SDL_GLContext ctx, int* ow, int* oh);
uint8_t* pc_photo_album(SDL_Window* main_win, int* ow, int* oh);

// Window point -> GamePad pixels (854x480) through where gfx_present put the picture (the window can be resized
// or fullscreen; black edges map to the nearest picture edge). Returns 1 when the point is on the picture.
static int mouse_to_pad(SDL_Window* win, int mx, int my, float* gx, float* gy) {
    int ww, wh, dw, dh, r[4];
    SDL_GetWindowSize(win, &ww, &wh);
    SDL_GL_GetDrawableSize(win, &dw, &dh);
    gfx_window_rect(r);
    float px = ww > 0 ? mx * (float)dw / ww : (float)mx, py = wh > 0 ? my * (float)dh / wh : (float)my;
    float x = r[2] > 0 ? (px - r[0]) * 854.0f / r[2] : 0, y = r[3] > 0 ? (py - r[1]) * 480.0f / r[3] : 0;
    int on = x >= 0 && x < 854.0f && y >= 0 && y < 480.0f;
    if (x < 0) x = 0;
    if (x > 853.0f) x = 853.0f;
    if (y < 0) y = 0;
    if (y > 479.0f) y = 479.0f;
    *gx = x; *gy = y;
    return on;
}

void plat_log(int level, const char* msg) {
    static const char* tag[] = { "ERROR", "warn", "info" };
    fprintf(stderr, "[%s] %s\n", tag[level < 0 || level > 2 ? 2 : level], msg);
    fflush(stderr);
}

// Scripted/fixed-step runs give the core a game-frame clock (1/60 s per frame from a fixed start) instead of the
// wall clock: the game seeds UnityEngine.Random from DateTime.Now.Millisecond (AmbientAudio.RandomizeTrack), so
// with the real clock two runs of the same script parted ways after the first music change.
static int fake_clock = 0;
static uint64_t fake_ns = 3600ull * 1000000000ull;
uint64_t plat_time_ns(void) {
    if (fake_clock) return fake_ns;
    return (uint64_t)SDL_GetPerformanceCounter() * 1000000000ull / SDL_GetPerformanceFrequency();
}

void plat_random(uint8_t* out, uint32_t n) {
    static uint64_t s = 0x9E3779B97F4A7C15ull;
    for (uint32_t i = 0; i < n; i++) {
        s ^= s << 13; s ^= s >> 7; s ^= s << 17;
        out[i] = (uint8_t)s;
    }
}

// ---------------------------------------------------------------- PNG (stored deflate, no zlib needed)

static uint32_t crc_table[256];
static void crc_init(void) {
    for (uint32_t n = 0; n < 256; n++) {
        uint32_t c = n;
        for (int k = 0; k < 8; k++) c = (c & 1) ? 0xedb88320u ^ (c >> 1) : c >> 1;
        crc_table[n] = c;
    }
}
static uint32_t crc(uint32_t c, const uint8_t* b, size_t n) {
    c ^= 0xffffffffu;
    for (size_t i = 0; i < n; i++) c = crc_table[(c ^ b[i]) & 0xff] ^ (c >> 8);
    return c ^ 0xffffffffu;
}
static void be32(uint8_t* p, uint32_t v) { p[0] = v >> 24; p[1] = v >> 16; p[2] = v >> 8; p[3] = v; }
static void chunk(FILE* f, const char* type, const uint8_t* data, uint32_t len) {
    uint8_t h[8];
    be32(h, len);
    memcpy(h + 4, type, 4);
    fwrite(h, 1, 8, f);
    if (len) fwrite(data, 1, len, f);
    uint32_t c = crc(0, (const uint8_t*)type, 4);
    c = crc(c, data, len);
    uint8_t t[4];
    be32(t, c);
    fwrite(t, 1, 4, f);
}

static int write_png(const char* path, const uint8_t* rgba, int w, int h) {
    FILE* f = fopen(path, "wb");
    if (!f) return 0;
    static const uint8_t sig[8] = { 137, 80, 78, 71, 13, 10, 26, 10 };
    fwrite(sig, 1, 8, f);
    uint8_t ihdr[13];
    be32(ihdr, (uint32_t)w);
    be32(ihdr + 4, (uint32_t)h);
    ihdr[8] = 8; ihdr[9] = 6; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
    chunk(f, "IHDR", ihdr, 13);
    size_t row = (size_t)w * 4 + 1, raw_len = row * h;
    uint8_t* raw = (uint8_t*)malloc(raw_len);
    for (int y = 0; y < h; y++) {
        raw[y * row] = 0;
        memcpy(raw + y * row + 1, rgba + (size_t)(h - 1 - y) * w * 4, (size_t)w * 4); // GL rows are bottom-up
    }
    size_t nblocks = (raw_len + 65534) / 65535;
    size_t z_len = 2 + raw_len + nblocks * 5 + 4;
    uint8_t* z = (uint8_t*)malloc(z_len);
    size_t o = 0;
    z[o++] = 0x78; z[o++] = 0x01;
    uint32_t a = 1, b = 0;
    for (size_t p = 0; p < raw_len; p += 65535) {
        size_t n = raw_len - p < 65535 ? raw_len - p : 65535;
        z[o++] = (p + n >= raw_len) ? 1 : 0;
        z[o++] = n & 0xff; z[o++] = n >> 8; z[o++] = ~n & 0xff; z[o++] = (~n >> 8) & 0xff;
        memcpy(z + o, raw + p, n);
        o += n;
        for (size_t i = 0; i < n; i++) { a = (a + raw[p + i]) % 65521; b = (b + a) % 65521; }
    }
    be32(z + o, (b << 16) | a);
    o += 4;
    chunk(f, "IDAT", z, (uint32_t)o);
    chunk(f, "IEND", NULL, 0);
    fclose(f);
    free(raw);
    free(z);
    return 1;
}

// ---------------------------------------------------------------- WAV capture (-wav file)

static void le32(uint8_t* p, uint32_t v) { p[0] = v; p[1] = v >> 8; p[2] = v >> 16; p[3] = v >> 24; }
static void le16(uint8_t* p, uint16_t v) { p[0] = v; p[1] = v >> 8; }

// 48 kHz stereo 16-bit RIFF header for `frames` frames.
static void wav_header(FILE* f, uint32_t frames) {
    uint8_t h[44];
    memcpy(h, "RIFF", 4); le32(h + 4, 36 + frames * 4); memcpy(h + 8, "WAVEfmt ", 8);
    le32(h + 16, 16); le16(h + 20, 1); le16(h + 22, 2); le32(h + 24, 48000); le32(h + 28, 48000 * 4);
    le16(h + 32, 4); le16(h + 34, 16); memcpy(h + 36, "data", 4); le32(h + 40, frames * 4);
    fseek(f, 0, SEEK_SET);
    fwrite(h, 1, 44, f);
    fseek(f, 0, SEEK_END);
}

// ---------------------------------------------------------------- script

typedef struct { int frame; char cmd[16]; char arg[32]; float x, y; } ScriptLine;

static uint32_t button_bit(const char* n) {
    static const struct { const char* n; uint32_t b; } t[] = {
        { "a", JG_BTN_A }, { "b", JG_BTN_B }, { "x", JG_BTN_X }, { "y", JG_BTN_Y }, { "l", JG_BTN_L },
        { "r", JG_BTN_R }, { "zl", JG_BTN_ZL }, { "zr", JG_BTN_ZR }, { "plus", JG_BTN_PLUS },
        { "minus", JG_BTN_MINUS }, { "up", JG_BTN_UP }, { "down", JG_BTN_DOWN }, { "left", JG_BTN_LEFT },
        { "right", JG_BTN_RIGHT },
    };
    for (size_t i = 0; i < sizeof(t) / sizeof(t[0]); i++) if (!strcmp(n, t[i].n)) return t[i].b;
    return 0;
}

// SDL scancode -> UnityEngine.KeyCode (0 = no Unity key). Layout-independent (US positions), as Unity's
// Windows player reports KeyCode by key position for letters/digits on a US layout.
static int unity_keycode(int sc) {
    if (sc >= SDL_SCANCODE_A && sc <= SDL_SCANCODE_Z) return 'a' + (sc - SDL_SCANCODE_A);
    if (sc >= SDL_SCANCODE_1 && sc <= SDL_SCANCODE_9) return '1' + (sc - SDL_SCANCODE_1);
    if (sc == SDL_SCANCODE_0) return '0';
    if (sc >= SDL_SCANCODE_KP_1 && sc <= SDL_SCANCODE_KP_9) return 257 + (sc - SDL_SCANCODE_KP_1);
    if (sc >= SDL_SCANCODE_F1 && sc <= SDL_SCANCODE_F12) return 282 + (sc - SDL_SCANCODE_F1);
    if (sc >= SDL_SCANCODE_F13 && sc <= SDL_SCANCODE_F15) return 294 + (sc - SDL_SCANCODE_F13);
    switch (sc) {
    case SDL_SCANCODE_BACKSPACE: return 8;
    case SDL_SCANCODE_TAB: return 9;
    case SDL_SCANCODE_RETURN: return 13;
    case SDL_SCANCODE_PAUSE: return 19;
    case SDL_SCANCODE_ESCAPE: return 27;
    case SDL_SCANCODE_SPACE: return 32;
    case SDL_SCANCODE_APOSTROPHE: return 39;
    case SDL_SCANCODE_COMMA: return 44;
    case SDL_SCANCODE_MINUS: return 45;
    case SDL_SCANCODE_PERIOD: return 46;
    case SDL_SCANCODE_SLASH: return 47;
    case SDL_SCANCODE_SEMICOLON: return 59;
    case SDL_SCANCODE_EQUALS: return 61;
    case SDL_SCANCODE_LEFTBRACKET: return 91;
    case SDL_SCANCODE_BACKSLASH: return 92;
    case SDL_SCANCODE_RIGHTBRACKET: return 93;
    case SDL_SCANCODE_GRAVE: return 96;
    case SDL_SCANCODE_DELETE: return 127;
    case SDL_SCANCODE_KP_0: return 256;
    case SDL_SCANCODE_KP_PERIOD: return 266;
    case SDL_SCANCODE_KP_DIVIDE: return 267;
    case SDL_SCANCODE_KP_MULTIPLY: return 268;
    case SDL_SCANCODE_KP_MINUS: return 269;
    case SDL_SCANCODE_KP_PLUS: return 270;
    case SDL_SCANCODE_KP_ENTER: return 271;
    case SDL_SCANCODE_KP_EQUALS: return 272;
    case SDL_SCANCODE_UP: return 273;
    case SDL_SCANCODE_DOWN: return 274;
    case SDL_SCANCODE_RIGHT: return 275;
    case SDL_SCANCODE_LEFT: return 276;
    case SDL_SCANCODE_INSERT: return 277;
    case SDL_SCANCODE_HOME: return 278;
    case SDL_SCANCODE_END: return 279;
    case SDL_SCANCODE_PAGEUP: return 280;
    case SDL_SCANCODE_PAGEDOWN: return 281;
    case SDL_SCANCODE_NUMLOCKCLEAR: return 300;
    case SDL_SCANCODE_CAPSLOCK: return 301;
    case SDL_SCANCODE_SCROLLLOCK: return 302;
    case SDL_SCANCODE_RSHIFT: return 303;
    case SDL_SCANCODE_LSHIFT: return 304;
    case SDL_SCANCODE_RCTRL: return 305;
    case SDL_SCANCODE_LCTRL: return 306;
    case SDL_SCANCODE_RALT: return 307;
    case SDL_SCANCODE_LALT: return 308;
    case SDL_SCANCODE_LGUI: return 311;
    case SDL_SCANCODE_RGUI: return 312;
    case SDL_SCANCODE_PRINTSCREEN: return 316;
    case SDL_SCANCODE_MENU: return 319;
    default: return 0;
    }
}

static int cmp_line(const void* a, const void* b) { return ((const ScriptLine*)a)->frame - ((const ScriptLine*)b)->frame; }

// ---------------------------------------------------------------- software keyboard stand-in
// Interactive runs answer a TMP_InputField's keyboard request by typing into the window (the Wii U host
// shows nn::swkbd instead): the text is shown in the window title, Enter = OK, Escape = Cancel. Game input
// is held back while typing and until every key / mouse button is let go afterwards. Scripted runs answer
// with "kbd" lines instead.
static int g_typing, g_typing_swallow;
static char g_type_buf[256];
static uint32_t g_type_limit;
static char g_type_hint[128];

static uint32_t utf8_len(const char* s) {
    uint32_t n = 0;
    for (; *s; s++) if (((unsigned char)*s & 0xC0) != 0x80) n++;
    return n;
}

static void typing_title(SDL_Window* win) {
    char t[512];
    snprintf(t, sizeof(t), "Keyboard%s%s: %s_   (Enter = OK, Esc = Cancel)", g_type_hint[0] ? " - " : "", g_type_hint, g_type_buf);
    SDL_SetWindowTitle(win, t);
}

static void typing_end(SDL_Window* win, int ok) {
    fprintf(stderr, "kbd (typed): '%s' %s\n", g_type_buf, ok ? "OK" : "cancelled");
    jg_core_kbd_done(ok ? g_type_buf : NULL, ok);
    g_typing = 0;
    g_typing_swallow = 1;
    SDL_StopTextInput();
    SDL_SetWindowTitle(win, "Beat the Boss Collection");
}

// One SDL event while typing; 1 if it was used.
static int typing_event(SDL_Window* win, const SDL_Event* e) {
    if (!g_typing) return 0;
    if (e->type == SDL_TEXTINPUT) {
        size_t have = strlen(g_type_buf), add = strlen(e->text.text);
        if (have + add < sizeof(g_type_buf) && (!g_type_limit || utf8_len(g_type_buf) + utf8_len(e->text.text) <= g_type_limit)) {
            memcpy(g_type_buf + have, e->text.text, add + 1);
            typing_title(win);
        }
        return 1;
    }
    if (e->type == SDL_KEYDOWN) {
        SDL_Keycode k = e->key.keysym.sym;
        if (k == SDLK_RETURN || k == SDLK_KP_ENTER) typing_end(win, 1);
        else if (k == SDLK_ESCAPE) typing_end(win, 0);
        else if (k == SDLK_BACKSPACE) {
            size_t n = strlen(g_type_buf);
            while (n > 0 && ((unsigned char)g_type_buf[n - 1] & 0xC0) == 0x80) n--; // continuation bytes
            if (n > 0) n--;
            g_type_buf[n] = 0;
            typing_title(win);
        }
        return 1;
    }
    return 0;
}

int main(int argc, char** argv) {
    // Started on its own (double-click: no root argument): the single-file build. The exe's folder is the root
    // (save\ and out\ are made there), the log goes to out\collection-log.txt, and the game data comes from the
    // pack appended to the exe (tools/pack-exe.ps1) unless a data\ folder sits beside it.
    if (argc < 2 || argv[1][0] == '-') {
#ifdef _WIN32
        char exe[1024];
        DWORD n = GetModuleFileNameA(NULL, exe, sizeof(exe));
        if (n > 0 && n < sizeof(exe)) {
            char dir[1024];
            snprintf(dir, sizeof(dir), "%s", exe);
            char* s = strrchr(dir, '\\');
            if (s) { *s = 0; SetCurrentDirectoryA(dir); }
            _mkdir("out");
            freopen("out\\collection-log.txt", "w", stderr);
            jg_core_pack_open(exe);
        }
#endif
        // Keep any options given after the exe name (e.g. -fps60).
        int nargc = argc + 1;
        char** nargv = (char**)malloc(sizeof(char*) * (nargc + 1));
        nargv[0] = argv[0];
        nargv[1] = ".";
        for (int i = 1; i < argc; i++) nargv[i + 1] = argv[i];
        nargv[nargc] = NULL;
        argc = nargc;
        argv = nargv;
    } else {
#ifdef _WIN32
        char exe[1024];
        DWORD n = GetModuleFileNameA(NULL, exe, sizeof(exe));
        if (n > 0 && n < sizeof(exe)) jg_core_pack_open(exe);
#endif
    }
    const char* root = argv[1];
    int w = 1280, h = 720, frames = 0, every = 0, hide = 0;
    const char* out = "out";
    const char* script_path = NULL;
    // -wav f: write the mixed output to f (and play it): exactly 800 frames (1/60 s) per game frame, so
    // the file lines up with the scripted frames whatever the real speed.
    const char* wav_path = NULL;
    int boot_arg = 0;
    // -live: scripted runs also take the real keyboard/mouse/controller. Off by default: the visible test window
    // takes the focus, so keys typed elsewhere (WASD...) or a drifting pad moved the player in play tests
    // (2026-11-28 play test: the player walked around the classroom with no script input).
    int live = 0;
    int cap60 = 0;
    // -cursor: show the OS mouse cursor over the window (hidden by default, like the Wii U, which has none).
    int show_cursor = 1; // BTB is played with the mouse on PC (left button = finger): cursor shown unless -nocursor
    for (int i = 2; i < argc; i++) {
        if (!strcmp(argv[i], "-live")) { live = 1; continue; }
        if (!strcmp(argv[i], "-fps60")) { cap60 = 1; continue; }
        if (!strcmp(argv[i], "-cursor")) { show_cursor = 1; continue; }
        if (!strcmp(argv[i], "-nocursor")) { show_cursor = 0; continue; }
        if (!strcmp(argv[i], "-w") && i + 1 < argc) w = atoi(argv[++i]);
        else if (!strcmp(argv[i], "-h") && i + 1 < argc) h = atoi(argv[++i]);
        else if (!strcmp(argv[i], "-frames") && i + 1 < argc) frames = atoi(argv[++i]);
        else if (!strcmp(argv[i], "-out") && i + 1 < argc) out = argv[++i];
        else if (!strcmp(argv[i], "-every") && i + 1 < argc) every = atoi(argv[++i]);
        else if (!strcmp(argv[i], "-script") && i + 1 < argc) script_path = argv[++i];
        else if (!strcmp(argv[i], "-hide")) hide = 1;
        else if (!strcmp(argv[i], "-wav") && i + 1 < argc) wav_path = argv[++i];
        else if (!strcmp(argv[i], "-boot") && i + 1 < argc) {
            // DEV boot mode for the core instead of <root>/boot.txt (';' separates lines), e.g.
            // -boot physics, -boot "scene Title Screen".
            char kv[256];
            snprintf(kv, sizeof(kv), "JG_BOOT=%s", argv[++i]);
            jg_core_set_env(kv);
            boot_arg = 1;
        }
    }
    ScriptLine* script = NULL;
    int nscript = 0;
    if (script_path) {
        FILE* f = fopen(script_path, "r");
        if (!f) { fprintf(stderr, "cannot open %s\n", script_path); return 2; }
        char line[256];
        while (fgets(line, sizeof(line), f)) {
            ScriptLine l = { 0 };
            if (line[0] == '#' || sscanf(line, "%d %15s", &l.frame, l.cmd) < 2) continue;
            if (!strcmp(l.cmd, "press") || !strcmp(l.cmd, "release")) sscanf(line, "%*d %*s %31s", l.arg);
            else if (!strcmp(l.cmd, "stick")) sscanf(line, "%*d %*s %31s %f %f", l.arg, &l.x, &l.y);
            else if (!strcmp(l.cmd, "touch")) sscanf(line, "%*d %*s %f %f", &l.x, &l.y);
            else if (!strcmp(l.cmd, "kbd")) { sscanf(line, "%*d %*s %31[^\r\n]", l.arg); }
            else if (!strcmp(l.cmd, "boot")) {
                // "<frame> boot <mode ...>": the DEV boot mode, as -boot (which wins if both are given).
                char kv[256] = "JG_BOOT=";
                sscanf(line, "%*d %*s %200[^\r\n]", kv + 8);
                if (!boot_arg) jg_core_set_env(kv);
                continue;
            }
            script = (ScriptLine*)realloc(script, sizeof(ScriptLine) * (nscript + 1));
            script[nscript++] = l;
        }
        fclose(f);
        qsort(script, nscript, sizeof(ScriptLine), cmp_line);
    }
    crc_init();
    if (SDL_Init(SDL_INIT_VIDEO | SDL_INIT_AUDIO | SDL_INIT_GAMECONTROLLER) != 0) {
        fprintf(stderr, "SDL_Init: %s\n", SDL_GetError());
        return 1;
    }
    SDL_GL_SetAttribute(SDL_GL_CONTEXT_MAJOR_VERSION, 3);
    SDL_GL_SetAttribute(SDL_GL_CONTEXT_MINOR_VERSION, 3);
    SDL_GL_SetAttribute(SDL_GL_CONTEXT_PROFILE_MASK, SDL_GL_CONTEXT_PROFILE_CORE);
    SDL_GL_SetAttribute(SDL_GL_DEPTH_SIZE, 24);
    SDL_Window* win = SDL_CreateWindow("Beat the Boss Collection", SDL_WINDOWPOS_CENTERED, SDL_WINDOWPOS_CENTERED, w, h,
                                       SDL_WINDOW_OPENGL | SDL_WINDOW_RESIZABLE | SDL_WINDOW_ALLOW_HIGHDPI |
                                       (hide ? SDL_WINDOW_HIDDEN : SDL_WINDOW_SHOWN));
    if (!win) { fprintf(stderr, "window: %s\n", SDL_GetError()); return 1; }
    SDL_GLContext ctx = SDL_GL_CreateContext(win);
    if (!ctx) { fprintf(stderr, "GL context: %s\n", SDL_GetError()); return 1; }
    // The game draws no cursor and the Wii U has none: hide the OS cursor over the window (-cursor shows it).
    if (!show_cursor) SDL_ShowCursor(SDL_DISABLE);
    // Text input only while the keyboard stand-in is up (SDL starts it on by default on desktops).
    SDL_StopTextInput();
    // No vsync: the frame limiter below paces frames to the chosen limit (or none).
    SDL_GL_SetSwapInterval(0);
    gfx_gl_load();
    gfx_init(w, h);

    // Audio: 48 kHz stereo pulled from the core.
    SDL_AudioSpec want = { 0 }, have;
    want.freq = 48000; want.format = AUDIO_S16SYS; want.channels = 2; want.samples = 1024;
    SDL_AudioDeviceID dev = SDL_OpenAudioDevice(NULL, 0, &want, &have, 0);
    int16_t abuf[2048 * 2];
    FILE* wav = NULL;
    uint32_t wav_frames = 0;
    if (wav_path) {
        wav = fopen(wav_path, "wb");
        if (!wav) { fprintf(stderr, "cannot write %s\n", wav_path); return 2; }
        wav_header(wav, 0);
    }

    fake_clock = (script_path || frames) && !live;
    if (jg_core_init(root) != 0 || jg_core_start((uint32_t)w, (uint32_t)h) == 0) {
        fprintf(stderr, "core failed to start\n");
        return 1;
    }
    if (dev) SDL_PauseAudioDevice(dev, 0);
#ifdef _WIN32
    _mkdir(out);
#endif
    SDL_GameController* pad = NULL;
    JgInput in = { 0 };
    uint32_t script_buttons = 0;
    float script_l[2] = { 0 }, script_r[2] = { 0 };
    int script_touch = 0;
    float script_t[2] = { 0 };
    int si = 0, shot_n = 0, quit = 0;
    uint8_t* pixels = (uint8_t*)malloc((size_t)w * h * 4);
    uint64_t last = plat_time_ns();
    for (int frame = 0; !quit && (frames == 0 || frame < frames); frame++) {
        SDL_Event e;
        float wheel = 0;
        int user_input = !script_path || live;
        while (SDL_PollEvent(&e)) {
            if (e.type == SDL_QUIT) quit = 1;
            if (e.type == SDL_CONTROLLERDEVICEADDED && !pad) pad = SDL_GameControllerOpen(e.cdevice.which);
            if (e.type == SDL_MOUSEWHEEL) wheel += (float)e.wheel.y;
            // Fullscreen (borderless, desktop resolution): F11 or Alt+Enter toggles; the maximise button and
            // window edges resize. The game keeps its 1280x720 picture, scaled to fit (gfx_present).
            if (e.type == SDL_KEYDOWN && !e.key.repeat && !g_typing &&
                (e.key.keysym.sym == SDLK_F11 || (e.key.keysym.sym == SDLK_RETURN && (e.key.keysym.mod & KMOD_ALT)))) {
                int fs = (SDL_GetWindowFlags(win) & SDL_WINDOW_FULLSCREEN_DESKTOP) != 0;
                SDL_SetWindowFullscreen(win, fs ? 0 : SDL_WINDOW_FULLSCREEN_DESKTOP);
            }
            // Window focus / minimise -> OnApplicationFocus / OnApplicationPause (only when the user drives the
            // game: scripted runs stay deterministic).
            if (e.type == SDL_WINDOWEVENT && user_input) {
                if (e.window.event == SDL_WINDOWEVENT_FOCUS_LOST) jg_core_app_focus(0);
                else if (e.window.event == SDL_WINDOWEVENT_FOCUS_GAINED) jg_core_app_focus(1);
                else if (e.window.event == SDL_WINDOWEVENT_MINIMIZED) jg_core_app_pause(1);
                else if (e.window.event == SDL_WINDOWEVENT_RESTORED) jg_core_app_pause(0);
            }
            typing_event(win, &e);
        }
        // Keyboard as Unity KeyCodes (Input.GetKey / inputString) + wheel; same gating as the pad input.
        {
            JgExtInput ext;
            memset(&ext, 0, sizeof(ext));
            if (user_input && !g_typing && !g_typing_swallow) {
                const Uint8* ks = SDL_GetKeyboardState(NULL);
                for (int sc = 0; sc < SDL_NUM_SCANCODES; sc++) {
                    int kc = ks[sc] ? unity_keycode(sc) : 0;
                    if (kc > 0 && kc < 512) ext.keys[kc / 32] |= 1u << (kc % 32);
                }
                ext.scroll = wheel;
            }
            ext.cursor[0] = ext.cursor[1] = -1.0f;
            if (user_input && !g_typing && SDL_GetMouseFocus() == win) {
                int mx, my;
                SDL_GetMouseState(&mx, &my);
                float gx, gy;
                if (mouse_to_pad(win, mx, my, &gx, &gy)) { ext.cursor[0] = gx; ext.cursor[1] = gy; }
            }
            jg_core_ext_input(&ext);
        }
        // Keyboard + controller -> JgInput (script input adds on top). Scripted runs: script input only (-live).
        const Uint8* k = SDL_GetKeyboardState(NULL);
        memset(&in, 0, sizeof(in));
        if (script_path && !live) goto script_input;
        // A text box asked for the keyboard: type into the window (software keyboard stand-in).
        if (!g_typing && jg_core_kbd_request(g_type_buf, sizeof(g_type_buf)) >= 0) {
            uint32_t ct = 0;
            int ml = 0;
            g_type_limit = 0;
            jg_core_kbd_info(&g_type_limit, &ct, &ml, g_type_hint, sizeof(g_type_hint));
            g_typing = 1;
            SDL_StartTextInput();
            typing_title(win);
            fprintf(stderr, "kbd: typing into the window (was '%s', limit %u)\n", g_type_buf, (unsigned)g_type_limit);
        }
        if (g_typing) goto script_input;
        if (g_typing_swallow) {
            int any = SDL_GetMouseState(NULL, NULL) != 0;
            for (int sc = 0; sc < SDL_NUM_SCANCODES && !any; sc++) any = k[sc] != 0;
            if (any) goto script_input;
            g_typing_swallow = 0;
        }
        struct { int sc; uint32_t b; } km[] = {
            { SDL_SCANCODE_SPACE, JG_BTN_A }, { SDL_SCANCODE_LSHIFT, JG_BTN_B }, { SDL_SCANCODE_E, JG_BTN_X },
            { SDL_SCANCODE_Q, JG_BTN_Y }, { SDL_SCANCODE_1, JG_BTN_L }, { SDL_SCANCODE_3, JG_BTN_R },
            { SDL_SCANCODE_Z, JG_BTN_ZL }, { SDL_SCANCODE_C, JG_BTN_ZR }, { SDL_SCANCODE_RETURN, JG_BTN_PLUS },
            { SDL_SCANCODE_BACKSPACE, JG_BTN_MINUS }, { SDL_SCANCODE_I, JG_BTN_UP }, { SDL_SCANCODE_K, JG_BTN_DOWN },
            { SDL_SCANCODE_J, JG_BTN_LEFT }, { SDL_SCANCODE_L, JG_BTN_RIGHT },
        };
        for (size_t i = 0; i < sizeof(km) / sizeof(km[0]); i++) if (k[km[i].sc]) in.buttons |= km[i].b;
        in.lx = (float)(k[SDL_SCANCODE_D] - k[SDL_SCANCODE_A]);
        in.ly = (float)(k[SDL_SCANCODE_W] - k[SDL_SCANCODE_S]);
        in.rx = (float)(k[SDL_SCANCODE_RIGHT] - k[SDL_SCANCODE_LEFT]);
        in.ry = (float)(k[SDL_SCANCODE_UP] - k[SDL_SCANCODE_DOWN]);
        if (pad) {
            float ax[4];
            for (int a = 0; a < 4; a++) ax[a] = SDL_GameControllerGetAxis(pad, (SDL_GameControllerAxis)a) / 32767.0f;
            if (ax[0] * ax[0] + ax[1] * ax[1] > in.lx * in.lx + in.ly * in.ly) { in.lx = ax[0]; in.ly = -ax[1]; }
            if (ax[2] * ax[2] + ax[3] * ax[3] > in.rx * in.rx + in.ry * in.ry) { in.rx = ax[2]; in.ry = -ax[3]; }
            in.lt = SDL_GameControllerGetAxis(pad, SDL_CONTROLLER_AXIS_TRIGGERLEFT) / 32767.0f;
            in.rt = SDL_GameControllerGetAxis(pad, SDL_CONTROLLER_AXIS_TRIGGERRIGHT) / 32767.0f;
            // PC layout by name (user 2026-12-17: A = touch/confirm, B = back): Xbox A bottom, B right, X left,
            // Y top (SDL maps PlayStation/Switch pads onto the same positions). The Wii U uses its own labels.
            struct { int b; uint32_t j; } bm[] = {
                { SDL_CONTROLLER_BUTTON_A, JG_BTN_A }, { SDL_CONTROLLER_BUTTON_B, JG_BTN_B },
                { SDL_CONTROLLER_BUTTON_X, JG_BTN_X }, { SDL_CONTROLLER_BUTTON_Y, JG_BTN_Y },
                { SDL_CONTROLLER_BUTTON_LEFTSHOULDER, JG_BTN_L }, { SDL_CONTROLLER_BUTTON_RIGHTSHOULDER, JG_BTN_R },
                { SDL_CONTROLLER_BUTTON_START, JG_BTN_PLUS }, { SDL_CONTROLLER_BUTTON_BACK, JG_BTN_MINUS },
                { SDL_CONTROLLER_BUTTON_DPAD_UP, JG_BTN_UP }, { SDL_CONTROLLER_BUTTON_DPAD_DOWN, JG_BTN_DOWN },
                { SDL_CONTROLLER_BUTTON_DPAD_LEFT, JG_BTN_LEFT }, { SDL_CONTROLLER_BUTTON_DPAD_RIGHT, JG_BTN_RIGHT },
                { SDL_CONTROLLER_BUTTON_LEFTSTICK, JG_BTN_STICKL }, { SDL_CONTROLLER_BUTTON_RIGHTSTICK, JG_BTN_STICKR },
            };
            for (size_t i = 0; i < sizeof(bm) / sizeof(bm[0]); i++)
                if (SDL_GameControllerGetButton(pad, (SDL_GameControllerButton)bm[i].b)) in.buttons |= bm[i].j;
            if (in.lt > 0.5f) in.buttons |= JG_BTN_ZL;
            if (in.rt > 0.5f) in.buttons |= JG_BTN_ZR;
        }
    script_input:;
        int want_shot = every > 0 && frame > 0 && frame % every == 0;
        while (si < nscript && script[si].frame <= frame) {
            ScriptLine* l = &script[si++];
            if (!strcmp(l->cmd, "press")) script_buttons |= button_bit(l->arg);
            else if (!strcmp(l->cmd, "release")) script_buttons &= ~button_bit(l->arg);
            else if (!strcmp(l->cmd, "stick")) {
                float* s = l->arg[0] == 'l' ? script_l : script_r;
                s[0] = l->x; s[1] = l->y;
            } else if (!strcmp(l->cmd, "shot")) want_shot = 1;
            else if (!strcmp(l->cmd, "quit")) quit = 1;
            else if (!strcmp(l->cmd, "touch")) { script_touch = 1; script_t[0] = l->x; script_t[1] = l->y; }
            else if (!strcmp(l->cmd, "untouch")) script_touch = 0;
            else if (!strcmp(l->cmd, "kbd")) {
                // Answers a pending software keyboard request ("-" = cancel).
                char cur[256];
                if (jg_core_kbd_request(cur, sizeof(cur)) >= 0) {
                    fprintf(stderr, "kbd: '%s' -> '%s'\n", cur, l->arg);
                    jg_core_kbd_done(l->arg, strcmp(l->arg, "-") != 0);
                } else fprintf(stderr, "kbd: no keyboard request\n");
            }
        }
        // Mouse = GamePad touchscreen (window pixels -> 854x480): left button = touch (touch bit 0), right
        // button = touch bit 1 (the game's right click; the Wii U has none, it uses a long press). Script
        // touches on top. Not while the keyboard stand-in is up or its keys are still held.
        {
            int mx, my;
            uint32_t mb = SDL_GetMouseState(&mx, &my);
            float gx, gy;
            mouse_to_pad(win, mx, my, &gx, &gy);
            if ((!script_path || live) && !g_typing && !g_typing_swallow) {
                if (mb & SDL_BUTTON(SDL_BUTTON_LEFT)) in.touch |= 1;
                if (mb & SDL_BUTTON(SDL_BUTTON_RIGHT)) in.touch |= 2;
                if (in.touch) { in.tx = gx; in.ty = gy; }
                // The mouse wheel goes to the core as notches + the cursor (JgExtInput, above): the games' own
                // scroll lists scroll by it (EZ GUI UIScrollList, see the btb1/btb2 UIManager PollTouchpad).
            }
            if (script_touch) { in.touch = 1; in.tx = script_t[0]; in.ty = script_t[1]; }
        }
        in.buttons |= script_buttons;
        if (script_l[0] || script_l[1]) { in.lx = script_l[0]; in.ly = script_l[1]; }
        if (script_r[0] || script_r[1]) { in.rx = script_r[0]; in.ry = script_r[1]; }

        // Scripted/fixed runs step exactly 1/60 s; interactive runs use real time.
        uint64_t now = plat_time_ns();
        double dt = (script_path || frames) ? 1.0 / 60.0 : (double)(now - last) / 1e9;
        last = now;
        if (fake_clock) fake_ns += 1000000000ull / 60;
        int tick = jg_core_tick(dt, &in);
        if (!tick) quit = 1;
        // Collection: the launcher picked a game, or a game quit back to the launcher (after this frame).
        int switch_to = tick >= JG_SWITCH ? tick - JG_SWITCH : -1;
        uint64_t t_tick = plat_time_ns();
        jg_core_render();
        uint64_t t_draw = plat_time_ns();
        // Perf line every 600 frames (~10 s): game update and draw cost, worst frame, frames over the 16.7 ms
        // budget, and real frame-to-frame gaps over 20 ms (a visible hitch).
        {
            static uint64_t sum_u = 0, sum_d = 0, max_u = 0, max_d = 0, prev_now = 0; static int over = 0, hitch = 0, n = 0;
            uint64_t u = t_tick - now, d = t_draw - t_tick;
            sum_u += u; sum_d += d; if (u > max_u) max_u = u; if (d > max_d) max_d = d;
            if (u + d > 16666667ull) over++;
            if (prev_now && now - prev_now > 20000000ull) hitch++;
            prev_now = now;
            if (++n == 600) {
                fprintf(stderr, "perf: update avg %.2f max %.2f ms, draw avg %.2f max %.2f ms, over budget %d, hitches %d (of 600)\n",
                    sum_u / 600 / 1e6, max_u / 1e6, sum_d / 600 / 1e6, max_d / 1e6, over, hitch);
                sum_u = sum_d = max_u = max_d = 0; over = hitch = n = 0;
            }
        }
        if (jg_core_dead()) { fprintf(stderr, "core died at frame %d\n", frame); quit = 1; }
        // BTB2 custom boss: the game asked for a camera photo or an album picture (the phones' Java plugin).
        {
            uint32_t pk = jg_core_photo_request();
            if (pk) {
                int pw = 0, ph = 0;
                uint8_t* px = NULL;
                if (!script_path && !hide) {
                    if (dev) SDL_PauseAudioDevice(dev, 1);
                    px = pk == 1 ? pc_photo_camera(win, ctx, &pw, &ph) : pc_photo_album(win, &pw, &ph);
                    if (dev) SDL_PauseAudioDevice(dev, 0);
                }
                int ok = 0;
                if (px) {
                    char p[600];
                    snprintf(p, sizeof(p), "%s/save", root);
#ifdef _WIN32
                    _mkdir(p);
#endif
                    snprintf(p, sizeof(p), "%s/save/collection_photo.img", root);
                    ok = write_png(p, px, pw, ph);
                    fprintf(stderr, "photo: %s %dx%d -> %s\n", pk == 1 ? "camera" : "album", pw, ph, ok ? p : "write failed");
                    free(px);
                }
                jg_core_photo_done(pk, ok);
                last = plat_time_ns();
            }
        }
        if (want_shot) {
            gfx_read_pixels(pixels);
            char p[512];
            snprintf(p, sizeof(p), "%s/shot_%04d_f%05d.png", out, shot_n++, frame);
            if (write_png(p, pixels, w, h)) fprintf(stderr, "shot %s\n", p);
        }
        {
            int dw, dh;
            SDL_GL_GetDrawableSize(win, &dw, &dh);
            gfx_present(dw, dh);
        }
        SDL_GL_SwapWindow(win);
        if (switch_to >= 0) {
            static const char* boots[] = { "launcher", "btb1", "btb2", "btb3" };
            const char* b = switch_to < 4 ? boots[switch_to] : "launcher";
            fprintf(stderr, "collection: switching to %s\n", b);
            if (dev) SDL_ClearQueuedAudio(dev);
            if (jg_core_reboot(b, (uint32_t)w, (uint32_t)h) != 0) { fprintf(stderr, "core failed to start %s\n", b); quit = 1; }
            last = plat_time_ns();
        }
        // Collection settings (launcher gear): FPS limit and fullscreen. -fps60 forces the phones' 60 fps cap.
        // PORT: unlocked by default on PC (user request 2026-12-16); fixed-step runs are never capped.
        uint32_t hs = jg_core_host_settings();
        uint32_t limit = cap60 ? 60 : (hs & 0xFFFFu);
        if (hs & (1u << 17)) {
            static int applied_fs = -1;
            int want = (hs >> 16) & 1;
            if (want != applied_fs && !hide) {
                SDL_SetWindowFullscreen(win, want ? SDL_WINDOW_FULLSCREEN_DESKTOP : 0);
                applied_fs = want;
            }
        }
        if (limit && !(script_path || frames)) {
            static uint64_t next_ns = 0;
            const uint64_t step = 1000000000ull / limit;
            uint64_t t = plat_time_ns();
            if (next_ns == 0 || t > next_ns + step * 4) next_ns = t; // first frame, or far behind: resync
            next_ns += step;
            while ((t = plat_time_ns()) < next_ns) {
                uint64_t left = next_ns - t;
                if (left > 2000000ull) SDL_Delay((Uint32)((left - 1000000ull) / 1000000ull)); // sleep, then spin the last ms
            }
        }
        if (wav) {
            jg_core_audio(abuf, 800);
            fwrite(abuf, 4, 800, wav);
            wav_frames += 800;
            if (dev && SDL_GetQueuedAudioSize(dev) < 48000 * 4) SDL_QueueAudio(dev, abuf, 800 * 4);
        } else if (script_path || frames) {
            // Fixed-step runs: 800 frames (1/60 s) per game frame like -wav, so AudioSource.time (which the
            // game reads: MissSlithers' quiz, JuiceSchool's fall music...) follows the game clock, not the
            // wall clock, and a script replays the same way however fast the PC is.
            jg_core_audio(abuf, 800);
            if (dev && SDL_GetQueuedAudioSize(dev) < 48000 * 4) SDL_QueueAudio(dev, abuf, 800 * 4);
        } else if (dev) {
            while (SDL_GetQueuedAudioSize(dev) < 48000 / 10 * 4) {
                jg_core_audio(abuf, 1024);
                SDL_QueueAudio(dev, abuf, 1024 * 4);
            }
        }
    }
    jg_core_quit(); // OnApplicationQuit
    if (wav) {
        wav_header(wav, wav_frames);
        fclose(wav);
        fprintf(stderr, "wav %s: %u frames\n", wav_path, wav_frames);
    }
    free(pixels);
    SDL_Quit();
    return 0;
}
