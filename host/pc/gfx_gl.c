// PC test host renderer: OpenGL 3.3 core, runs the core's command list (jg_core.h JG_OP_*).
#include "jg_core.h"
#include "shaders.h"
#include <SDL.h>
#include <SDL_opengl.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define GLF(ret, name, args) typedef ret(APIENTRY* PFN_##name) args; static PFN_##name p##name;
#include "gl3_funcs.inc"
#undef GLF

void gfx_gl_load(void) {
#define GLF(ret, name, args) p##name = (PFN_##name)SDL_GL_GetProcAddress(#name);
#include "gl3_funcs.inc"
#undef GLF
}

typedef struct {
    GLuint vao, vbo, ibo;
    uint32_t nidx;
    int used;
} Mesh;

typedef struct {
    GLuint tex;
    int used;
    // Render targets (gfx_rt_create): the texture is the FBO's colour attachment.
    GLuint fbo, depth;
    int rt, w, h;
} Tex;

typedef struct {
    GLuint prog;
    GLint proj, view, model, params, globals, cam, tex[JG_MAX_TEX];
} Prog;

#define MAX_MESHES 65536
#define MAX_TEX 8192
static Mesh g_meshes[MAX_MESHES];
static Tex g_tex[MAX_TEX];
static Prog g_progs[JG_NUM_SHADERS];
static GLuint g_white;
static int g_w = 1280, g_h = 720;
// The game's screen: an off-screen g_w x g_h target (colour + depth/stencil). gfx_present scales it into the
// window (any size, fullscreen), keeping 16:9 with black edges; the core always sees g_w x g_h.
static GLuint g_screen_fbo, g_screen_tex, g_screen_depth;

static GLuint compile(GLenum type, const char* src) {
    const char* parts[2] = { "#version 330 core\n", src };
    GLuint s = pglCreateShader(type);
    pglShaderSource(s, 2, parts, NULL);
    pglCompileShader(s);
    GLint ok = 0;
    pglGetShaderiv(s, GL_COMPILE_STATUS, &ok);
    if (!ok) {
        char log[2048];
        pglGetShaderInfoLog(s, sizeof(log), NULL, log);
        fprintf(stderr, "shader compile failed:\n%s\n", log);
    }
    return s;
}

static void build_prog(int i) {
    Prog* p = &g_progs[i];
    const char* vs = jg_vs_source(i);
    const char* fs = jg_fs_source(i);
    if (!vs || !fs) { p->prog = 0; return; }
    p->prog = pglCreateProgram();
    pglAttachShader(p->prog, compile(GL_VERTEX_SHADER, vs));
    pglAttachShader(p->prog, compile(GL_FRAGMENT_SHADER, fs));
    pglBindAttribLocation(p->prog, 0, "a_pos");
    pglBindAttribLocation(p->prog, 1, "a_normal");
    pglBindAttribLocation(p->prog, 2, "a_uv");
    pglBindAttribLocation(p->prog, 3, "a_color");
    pglBindFragDataLocation(p->prog, 0, "o_color");
    pglLinkProgram(p->prog);
    GLint ok = 0;
    pglGetProgramiv(p->prog, GL_LINK_STATUS, &ok);
    if (!ok) {
        char log[2048];
        pglGetProgramInfoLog(p->prog, sizeof(log), NULL, log);
        fprintf(stderr, "program %d link failed:\n%s\n", i, log);
        pglDeleteProgram(p->prog);
        p->prog = 0;
        return;
    }
    p->proj = pglGetUniformLocation(p->prog, "u_proj");
    p->view = pglGetUniformLocation(p->prog, "u_view");
    p->model = pglGetUniformLocation(p->prog, "u_model");
    p->params = pglGetUniformLocation(p->prog, "u_params");
    p->globals = pglGetUniformLocation(p->prog, "u_globals");
    p->cam = pglGetUniformLocation(p->prog, "u_cam");
    char n[16];
    pglUseProgram(p->prog);
    for (int t = 0; t < JG_MAX_TEX; t++) {
        snprintf(n, sizeof(n), "u_tex%d", t);
        p->tex[t] = pglGetUniformLocation(p->prog, n);
        if (p->tex[t] >= 0) pglUniform1i(p->tex[t], t);
    }
}

void gfx_init(int w, int h) {
    g_w = w;
    g_h = h;
    for (int i = 0; i < JG_NUM_SHADERS; i++) build_prog(i);
    uint32_t white = 0xffffffffu;
    glGenTextures(1, &g_white);
    glBindTexture(GL_TEXTURE_2D, g_white);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA8, 1, 1, 0, GL_RGBA, GL_UNSIGNED_BYTE, &white);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_NEAREST);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_NEAREST);
    glGenTextures(1, &g_screen_tex);
    glBindTexture(GL_TEXTURE_2D, g_screen_tex);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA8, w, h, 0, GL_RGBA, GL_UNSIGNED_BYTE, NULL);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_LINEAR);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_LINEAR);
    pglGenRenderbuffers(1, &g_screen_depth);
    pglBindRenderbuffer(GL_RENDERBUFFER, g_screen_depth);
    pglRenderbufferStorage(GL_RENDERBUFFER, GL_DEPTH24_STENCIL8, w, h);
    pglBindRenderbuffer(GL_RENDERBUFFER, 0);
    pglGenFramebuffers(1, &g_screen_fbo);
    pglBindFramebuffer(GL_FRAMEBUFFER, g_screen_fbo);
    pglFramebufferTexture2D(GL_FRAMEBUFFER, GL_COLOR_ATTACHMENT0, GL_TEXTURE_2D, g_screen_tex, 0);
    pglFramebufferRenderbuffer(GL_FRAMEBUFFER, GL_DEPTH_STENCIL_ATTACHMENT, GL_RENDERBUFFER, g_screen_depth);
    if (pglCheckFramebufferStatus(GL_FRAMEBUFFER) != GL_FRAMEBUFFER_COMPLETE) {
        fprintf(stderr, "gfx_init: screen framebuffer incomplete, drawing straight to the window\n");
        pglBindFramebuffer(GL_FRAMEBUFFER, 0);
        g_screen_fbo = 0;
    }
    glViewport(0, 0, w, h);
}

void gfx_resize(int w, int h) { g_w = w; g_h = h; }

// Shows the game's screen in a win_w x win_h window (drawable pixels): scaled to fit, centred, black edges.
// The rect used is stored so the mouse can be mapped back (gfx_window_rect).
static int g_pres[4] = { 0, 0, 1280, 720 };
void gfx_present(int win_w, int win_h) {
    if (win_w <= 0 || win_h <= 0) return;
    int dw = win_w, dh = (int)((long long)win_w * g_h / g_w);
    if (dh > win_h) { dh = win_h; dw = (int)((long long)win_h * g_w / g_h); }
    int dx = (win_w - dw) / 2, dy = (win_h - dh) / 2;
    g_pres[0] = dx; g_pres[1] = dy; g_pres[2] = dw; g_pres[3] = dh;
    if (!g_screen_fbo) return;
    pglBindFramebuffer(GL_FRAMEBUFFER, 0);
    glDisable(GL_SCISSOR_TEST);
    glViewport(0, 0, win_w, win_h);
    glClearColor(0, 0, 0, 1);
    glClear(GL_COLOR_BUFFER_BIT);
    pglBindFramebuffer(GL_READ_FRAMEBUFFER, g_screen_fbo);
    pglBindFramebuffer(GL_DRAW_FRAMEBUFFER, 0);
    pglBlitFramebuffer(0, 0, g_w, g_h, dx, win_h - dy - dh, dx + dw, win_h - dy, GL_COLOR_BUFFER_BIT,
        (dw == g_w && dh == g_h) ? GL_NEAREST : GL_LINEAR);
    pglBindFramebuffer(GL_FRAMEBUFFER, g_screen_fbo);
    glViewport(0, 0, g_w, g_h);
}
// Where the game picture sits in the window (top-left x, y, w, h in drawable pixels), from the last present.
void gfx_window_rect(int* r) { for (int i = 0; i < 4; i++) r[i] = g_pres[i]; }

uint32_t gfx_mesh_create(const JgVertex* v, uint32_t nverts, const uint32_t* idx, uint32_t nidx) {
    uint32_t id = 0;
    for (uint32_t i = 1; i < MAX_MESHES; i++) if (!g_meshes[i].used) { id = i; break; }
    if (!id) return 0;
    Mesh* m = &g_meshes[id];
    pglGenVertexArrays(1, &m->vao);
    pglBindVertexArray(m->vao);
    pglGenBuffers(1, &m->vbo);
    pglBindBuffer(GL_ARRAY_BUFFER, m->vbo);
    pglBufferData(GL_ARRAY_BUFFER, (GLsizeiptr)nverts * sizeof(JgVertex), v, GL_STATIC_DRAW);
    pglGenBuffers(1, &m->ibo);
    pglBindBuffer(GL_ELEMENT_ARRAY_BUFFER, m->ibo);
    pglBufferData(GL_ELEMENT_ARRAY_BUFFER, (GLsizeiptr)nidx * 4, idx, GL_STATIC_DRAW);
    pglEnableVertexAttribArray(0);
    pglVertexAttribPointer(0, 3, GL_FLOAT, GL_FALSE, sizeof(JgVertex), (void*)0);
    pglEnableVertexAttribArray(1);
    pglVertexAttribPointer(1, 3, GL_FLOAT, GL_FALSE, sizeof(JgVertex), (void*)12);
    pglEnableVertexAttribArray(2);
    pglVertexAttribPointer(2, 2, GL_FLOAT, GL_FALSE, sizeof(JgVertex), (void*)24);
    pglEnableVertexAttribArray(3);
    pglVertexAttribPointer(3, 4, GL_FLOAT, GL_FALSE, sizeof(JgVertex), (void*)32);
    pglBindVertexArray(0);
    m->nidx = nidx;
    m->used = 1;
    return id;
}

uint32_t gfx_mesh_update(uint32_t id, const JgVertex* v, uint32_t nverts, const uint32_t* idx, uint32_t nidx) {
    if (id == 0 || id >= MAX_MESHES || !g_meshes[id].used) {
        id = gfx_mesh_create(v, nverts, idx, nidx);
        return id;
    }
    // Streaming update: respecify the buffers (the driver orphans the old storage).
    // nidx 0 with vertices = vertex-only update (CPU skinning): the index buffer stays.
    Mesh* m = &g_meshes[id];
    int keep_idx = nidx == 0 && nverts > 0;
    pglBindVertexArray(0);
    pglBindBuffer(GL_ARRAY_BUFFER, m->vbo);
    pglBufferData(GL_ARRAY_BUFFER, (GLsizeiptr)nverts * sizeof(JgVertex), v, GL_STREAM_DRAW);
    if (!keep_idx) {
        pglBindBuffer(GL_ELEMENT_ARRAY_BUFFER, m->ibo);
        pglBufferData(GL_ELEMENT_ARRAY_BUFFER, (GLsizeiptr)nidx * 4, idx, GL_STREAM_DRAW);
        pglBindBuffer(GL_ELEMENT_ARRAY_BUFFER, 0);
        m->nidx = nidx;
    }
    pglBindBuffer(GL_ARRAY_BUFFER, 0);
    return id;
}

void gfx_mesh_free(uint32_t id) {
    if (id == 0 || id >= MAX_MESHES || !g_meshes[id].used) return;
    Mesh* m = &g_meshes[id];
    pglDeleteBuffers(1, &m->vbo);
    pglDeleteBuffers(1, &m->ibo);
    pglDeleteVertexArrays(1, &m->vao);
    memset(m, 0, sizeof(*m));
}

uint32_t gfx_tex_create(uint32_t w, uint32_t h, const uint8_t* rgba, uint32_t mips, uint32_t clamp) {
    uint32_t id = 0;
    for (uint32_t i = 1; i < MAX_TEX; i++) if (!g_tex[i].used) { id = i; break; }
    if (!id) return 0;
    Tex* t = &g_tex[id];
    glGenTextures(1, &t->tex);
    glBindTexture(GL_TEXTURE_2D, t->tex);
    glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA8, (GLsizei)w, (GLsizei)h, 0, GL_RGBA, GL_UNSIGNED_BYTE, rgba);
    if (mips) pglGenerateMipmap(GL_TEXTURE_2D);
    // clamp bit 0: clamp to edge; bit 1 (JG_TEX_POINT): point filtering (pixel-font atlases).
    int point = (clamp & 2) != 0;
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, point ? (mips ? GL_NEAREST_MIPMAP_NEAREST : GL_NEAREST) : (mips ? GL_LINEAR_MIPMAP_LINEAR : GL_LINEAR));
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, point ? GL_NEAREST : GL_LINEAR);
    GLint wrap = (clamp & 1) ? GL_CLAMP_TO_EDGE : GL_REPEAT;
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, wrap);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, wrap);
    t->used = 1;
    return id;
}

void gfx_tex_free(uint32_t id) {
    if (id == 0 || id >= MAX_TEX || !g_tex[id].used) return;
    if (g_tex[id].fbo) pglDeleteFramebuffers(1, &g_tex[id].fbo);
    if (g_tex[id].depth) pglDeleteRenderbuffers(1, &g_tex[id].depth);
    glDeleteTextures(1, &g_tex[id].tex);
    memset(&g_tex[id], 0, sizeof(Tex));
}

static void tex_params(uint32_t flags) {
    int point = (flags & JG_TEX_POINT) != 0;
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, point ? GL_NEAREST : GL_LINEAR);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, point ? GL_NEAREST : GL_LINEAR);
    GLint wrap = (flags & JG_TEX_CLAMP) ? GL_CLAMP_TO_EDGE : GL_REPEAT;
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, wrap);
    glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, wrap);
}

// Render target = an RGBA8 texture + FBO (+ D24S8 renderbuffer). GL keeps row 0 at the bottom for FBOs, which
// is the picture orientation jg_core.h asks for, so nothing is flipped here.
uint32_t gfx_rt_create(uint32_t w, uint32_t h, uint32_t flags) {
    if (w == 0) w = 1;
    if (h == 0) h = 1;
    if (w > 8192 || h > 8192) return 0;
    uint32_t id = 0;
    for (uint32_t i = 1; i < MAX_TEX; i++) if (!g_tex[i].used) { id = i; break; }
    if (!id) return 0;
    Tex* t = &g_tex[id];
    memset(t, 0, sizeof(*t));
    glGenTextures(1, &t->tex);
    glBindTexture(GL_TEXTURE_2D, t->tex);
#ifndef GL_RGBA16F
#define GL_RGBA16F 0x881A
#endif
#ifndef GL_HALF_FLOAT
#define GL_HALF_FLOAT 0x140B
#endif
    if (flags & JG_RT_HALF)
        glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA16F, (GLsizei)w, (GLsizei)h, 0, GL_RGBA, GL_HALF_FLOAT, NULL);
    else
        glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA8, (GLsizei)w, (GLsizei)h, 0, GL_RGBA, GL_UNSIGNED_BYTE, NULL);
    tex_params(flags);
    pglGenFramebuffers(1, &t->fbo);
    pglBindFramebuffer(GL_FRAMEBUFFER, t->fbo);
    pglFramebufferTexture2D(GL_FRAMEBUFFER, GL_COLOR_ATTACHMENT0, GL_TEXTURE_2D, t->tex, 0);
    if (flags & JG_RT_DEPTH) {
        pglGenRenderbuffers(1, &t->depth);
        pglBindRenderbuffer(GL_RENDERBUFFER, t->depth);
        pglRenderbufferStorage(GL_RENDERBUFFER, GL_DEPTH24_STENCIL8, (GLsizei)w, (GLsizei)h);
        pglFramebufferRenderbuffer(GL_FRAMEBUFFER, GL_DEPTH_STENCIL_ATTACHMENT, GL_RENDERBUFFER, t->depth);
        pglBindRenderbuffer(GL_RENDERBUFFER, 0);
    }
    GLenum st = pglCheckFramebufferStatus(GL_FRAMEBUFFER);
    t->used = 1;
    t->rt = 1;
    t->w = (int)w;
    t->h = (int)h;
    if (st != GL_FRAMEBUFFER_COMPLETE) {
        fprintf(stderr, "gfx_rt_create %ux%u: framebuffer incomplete (0x%x)\n", w, h, st);
        pglBindFramebuffer(GL_FRAMEBUFFER, g_screen_fbo);
        gfx_tex_free(id);
        return 0;
    }
    glDisable(GL_SCISSOR_TEST);
    glViewport(0, 0, (GLsizei)w, (GLsizei)h);
    glClearColor(0, 0, 0, 0);
    glDepthMask(GL_TRUE);
    glClearDepth(1.0);
    glClear(GL_COLOR_BUFFER_BIT | ((flags & JG_RT_DEPTH) ? GL_DEPTH_BUFFER_BIT | GL_STENCIL_BUFFER_BIT : 0));
    pglBindFramebuffer(GL_FRAMEBUFFER, g_screen_fbo);
    glViewport(0, 0, g_w, g_h);
    return id;
}

void gfx_tex_flags(uint32_t id, uint32_t flags) {
    if (id == 0 || id >= MAX_TEX || !g_tex[id].used) return;
    glBindTexture(GL_TEXTURE_2D, g_tex[id].tex);
    tex_params(flags);
    if (!g_tex[id].rt) {
        // (A mip-mapped texture keeps a mip min filter.)
        GLint lv = 0;
        glGetTexLevelParameteriv(GL_TEXTURE_2D, 1, GL_TEXTURE_WIDTH, &lv);
        if (lv > 0) glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, (flags & JG_TEX_POINT) ? GL_NEAREST_MIPMAP_NEAREST : GL_LINEAR_MIPMAP_LINEAR);
    }
}

int gfx_rt_read(uint32_t id, uint32_t x, uint32_t y, uint32_t w, uint32_t h, uint8_t* out) {
    GLuint fbo = g_screen_fbo;
    uint32_t tw = (uint32_t)g_w, th = (uint32_t)g_h;
    if (id) {
        if (id >= MAX_TEX || !g_tex[id].used || !g_tex[id].rt) return 0;
        fbo = g_tex[id].fbo;
        tw = (uint32_t)g_tex[id].w;
        th = (uint32_t)g_tex[id].h;
    }
    if (!w || !h || x >= tw || y >= th || w > tw - x || h > th - y) return 0;
    pglBindFramebuffer(GL_FRAMEBUFFER, fbo);
    glPixelStorei(GL_PACK_ALIGNMENT, 1);
    glReadPixels((GLint)x, (GLint)y, (GLsizei)w, (GLsizei)h, GL_RGBA, GL_UNSIGNED_BYTE, out);
    pglBindFramebuffer(GL_FRAMEBUFFER, g_screen_fbo);
    return 1;
}

void gfx_reset(void) {
    for (uint32_t i = 1; i < MAX_MESHES; i++) gfx_mesh_free(i);
    for (uint32_t i = 1; i < MAX_TEX; i++) gfx_tex_free(i);
    // A game switch (jg_core_reboot) starts from black: the screen target kept the last game's (or the
    // launcher's) picture, and the next game's first frames (BTB2's fading splash) blended over it.
    if (g_screen_fbo) {
        pglBindFramebuffer(GL_FRAMEBUFFER, g_screen_fbo);
        glDisable(GL_SCISSOR_TEST);
        glViewport(0, 0, g_w, g_h);
        glClearColor(0, 0, 0, 1);
        glClear(GL_COLOR_BUFFER_BIT | GL_DEPTH_BUFFER_BIT);
    }
}

static float f(uint32_t w) { float r; memcpy(&r, &w, 4); return r; }

// Viewport + scissor (x, y, w, h from the top-left) inside a tw x th target; the whole target when w or h is 0
// or the rect covers it.
static void set_rect(uint32_t x, uint32_t y, uint32_t w, uint32_t h, uint32_t tw, uint32_t th) {
    if (w == 0 || h == 0 || x >= tw || y >= th || (x == 0 && y == 0 && w >= tw && h >= th)) {
        glViewport(0, 0, (GLsizei)tw, (GLsizei)th);
        glDisable(GL_SCISSOR_TEST);
    } else {
        if (w > tw - x) w = tw - x;
        if (h > th - y) h = th - y;
        GLint gy = (GLint)th - (GLint)y - (GLint)h;
        glViewport((GLint)x, gy, (GLsizei)w, (GLsizei)h);
        glScissor((GLint)x, gy, (GLsizei)w, (GLsizei)h);
        glEnable(GL_SCISSOR_TEST);
    }
}

static void frame_body(const uint32_t* c, uint32_t n);

void gfx_frame(const uint32_t* c, uint32_t n) {
    pglBindFramebuffer(GL_FRAMEBUFFER, g_screen_fbo);
    frame_body(c, n);
    pglBindFramebuffer(GL_FRAMEBUFFER, g_screen_fbo);
    glViewport(0, 0, g_w, g_h);
    glDisable(GL_SCISSOR_TEST);
}

static void frame_body(const uint32_t* c, uint32_t n) {
    float proj[16] = { 0 }, view[16] = { 0 }, cam[4] = { 0 }, globals[JG_NUM_GLOBALS * 4] = { 0 };
    uint32_t i = 0;
    int discard = 0; // after an RTARGET that is not a target: draw nothing until the next TARGET
    glViewport(0, 0, g_w, g_h);
    glDisable(GL_SCISSOR_TEST);
    while (i < n) {
        uint32_t op = c[i++];
        if (op == JG_OP_END) break;
        switch (op) {
        case JG_OP_VIEW:
            if (i + 36 > n) return;
            for (int k = 0; k < 16; k++) proj[k] = f(c[i + k]);
            for (int k = 0; k < 16; k++) view[k] = f(c[i + 16 + k]);
            for (int k = 0; k < 4; k++) cam[k] = f(c[i + 32 + k]);
            i += 36;
            break;
        case JG_OP_CLEAR: {
            if (i + 5 > n) return;
            uint32_t fl = c[i + 4];
            if (discard) { i += 5; break; }
            glClearColor(f(c[i]), f(c[i + 1]), f(c[i + 2]), f(c[i + 3]));
            glDepthMask(GL_TRUE);
            glClear(((fl & 1) ? GL_COLOR_BUFFER_BIT : 0) | ((fl & 2) ? GL_DEPTH_BUFFER_BIT : 0));
            i += 5;
            break;
        }
        case JG_OP_GLOBALS: {
            uint32_t cnt = c[i++];
            if (i + cnt * 4 > n || cnt > JG_NUM_GLOBALS) return;
            for (uint32_t k = 0; k < cnt * 4; k++) globals[k] = f(c[i + k]);
            i += cnt * 4;
            break;
        }
        case JG_OP_TARGET: {
            if (i + 5 > n) return;
            // (PC: one window = the TV picture.) x, y, w, h: viewport + scissor, from the top-left like the
            // Wii U host; the whole window when w or h is 0 or the rect covers it.
            pglBindFramebuffer(GL_FRAMEBUFFER, g_screen_fbo);
            discard = 0;
            set_rect(c[i + 1], c[i + 2], c[i + 3], c[i + 4], (uint32_t)g_w, (uint32_t)g_h);
            i += 5;
            break;
        }
        case JG_OP_RTARGET: {
            if (i + 5 > n) return;
            uint32_t id = c[i];
            if (id && id < MAX_TEX && g_tex[id].used && g_tex[id].rt) {
                pglBindFramebuffer(GL_FRAMEBUFFER, g_tex[id].fbo);
                set_rect(c[i + 1], c[i + 2], c[i + 3], c[i + 4], (uint32_t)g_tex[id].w, (uint32_t)g_tex[id].h);
                discard = 0;
            } else {
                discard = 1;
                static int bad;
                if (bad++ < 5) fprintf(stderr, "gfx_frame: RTARGET %u is not a render target\n", id);
                pglBindFramebuffer(GL_FRAMEBUFFER, g_screen_fbo);
                set_rect(0, 0, 0, 0, (uint32_t)g_w, (uint32_t)g_h);
            }
            i += 5;
            break;
        }
        case JG_OP_DRAW: {
            if (i + 16 > n) return;
            uint32_t mesh = c[i], shader = c[i + 1], state = c[i + 2];
            float model[12];
            for (int k = 0; k < 12; k++) model[k] = f(c[i + 3 + k]);
            uint32_t np = c[i + 15];
            i += 16;
            if (np > JG_MAX_PARAMS || i + np * 4 + 1 > n) return;
            float params[JG_MAX_PARAMS * 4];
            for (uint32_t k = 0; k < np * 4; k++) params[k] = f(c[i + k]);
            i += np * 4;
            uint32_t nt = c[i++];
            if (nt > JG_MAX_TEX || i + nt > n) return;
            uint32_t tex[JG_MAX_TEX] = { 0 };
            for (uint32_t k = 0; k < nt; k++) tex[k] = c[i + k];
            i += nt;
            if (discard || mesh == 0 || mesh >= MAX_MESHES || !g_meshes[mesh].used || shader >= JG_NUM_SHADERS) break;
            Prog* p = &g_progs[shader];
            if (!p->prog) break;
            pglUseProgram(p->prog);
            pglUniformMatrix4fv(p->proj, 1, GL_FALSE, proj);
            pglUniformMatrix4fv(p->view, 1, GL_FALSE, view);
            pglUniform4fv(p->model, 3, model);
            if (np) pglUniform4fv(p->params, (GLsizei)np, params);
            pglUniform4fv(p->globals, JG_NUM_GLOBALS, globals);
            pglUniform4fv(p->cam, 1, cam);
            for (int t = 0; t < JG_MAX_TEX; t++) {
                pglActiveTexture(GL_TEXTURE0 + t);
                uint32_t id = tex[t];
                // Diagnostic (2026-12-16, BTB1 Scythe blood splats drew as white squares): a draw naming a texture
                // the host does not have (freed / never made) samples white; say so once per id.
                if (id && (id >= MAX_TEX || !g_tex[id].used)) {
                    static uint8_t told[MAX_TEX];
                    if (id >= MAX_TEX || !told[id]) { if (id < MAX_TEX) told[id] = 1; fprintf(stderr, "gfx: draw with missing texture id %u (shader %u)\n", id, shader); }
                }
                glBindTexture(GL_TEXTURE_2D, (id && id < MAX_TEX && g_tex[id].used) ? g_tex[id].tex : g_white);
            }
            pglActiveTexture(GL_TEXTURE0);
            // Unity's view space is left-handed; with this projection front faces wind clockwise on screen.
            if (state & JG_STATE_CULL_NONE) glDisable(GL_CULL_FACE);
            else {
                glEnable(GL_CULL_FACE);
                glFrontFace(GL_CW);
                glCullFace((state & JG_STATE_CULL_FRONT) ? GL_FRONT : GL_BACK);
            }
            if (state & JG_STATE_DEPTH_ALWAYS) { glEnable(GL_DEPTH_TEST); glDepthFunc(GL_ALWAYS); }
            else if (state & JG_STATE_NO_DEPTH_TEST) glDisable(GL_DEPTH_TEST);
            else { glEnable(GL_DEPTH_TEST); glDepthFunc(GL_LEQUAL); }
            glDepthMask((state & JG_STATE_NO_DEPTH_WRITE) ? GL_FALSE : GL_TRUE);
            if (state & JG_STATE_BLEND_ALPHA) { glEnable(GL_BLEND); glBlendFunc(GL_SRC_ALPHA, GL_ONE_MINUS_SRC_ALPHA); }
            else if (state & JG_STATE_BLEND_ADD) { glEnable(GL_BLEND); glBlendFunc(GL_SRC_ALPHA, GL_ONE); }
            else if (state & JG_STATE_BLEND_ONE_ONE) { glEnable(GL_BLEND); glBlendFunc(GL_ONE, GL_ONE); }
            else if (state & JG_STATE_BLEND_PREMUL) { glEnable(GL_BLEND); glBlendFunc(GL_ONE, GL_ONE_MINUS_SRC_ALPHA); }
            else if (state & JG_STATE_BLEND_DSTCOLOR_ONE) { glEnable(GL_BLEND); glBlendFunc(GL_DST_COLOR, GL_ONE); }
            else if (state & JG_STATE_BLEND_SUB) { glEnable(GL_BLEND); glBlendFunc(GL_SRC_ALPHA, GL_ONE); }
            else if (state & JG_STATE_BLEND_MUL) { glEnable(GL_BLEND); glBlendFunc(GL_DST_COLOR, GL_ZERO); }
            else if (state & JG_STATE_BLEND_SOFT_ADD) { glEnable(GL_BLEND); glBlendFunc(GL_ONE, GL_ONE_MINUS_SRC_COLOR); }
            else glDisable(GL_BLEND);
            pglBlendEquation((state & JG_STATE_BLEND_SUB) ? GL_FUNC_REVERSE_SUBTRACT : GL_FUNC_ADD);
            if (g_meshes[mesh].nidx == 0) break;
            pglBindVertexArray(g_meshes[mesh].vao);
            glDrawElements(GL_TRIANGLES, (GLsizei)g_meshes[mesh].nidx, GL_UNSIGNED_INT, 0);
            pglBindVertexArray(0);
            break;
        }
        default:
            fprintf(stderr, "gfx_frame: bad op %u at %u\n", op, i - 1);
            return;
        }
    }
}

void gfx_read_pixels(uint8_t* rgba) {
    pglBindFramebuffer(GL_FRAMEBUFFER, g_screen_fbo);
    glReadPixels(0, 0, g_w, g_h, GL_RGBA, GL_UNSIGNED_BYTE, rgba);
}
