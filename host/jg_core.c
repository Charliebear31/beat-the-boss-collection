// wasm2c instance of the Rust core, wasm memory access and the WASI subset it uses.
// Adapted from ruffle-wiiu/host/rw_core.c (WASI part unchanged).
//
// On big-endian hosts (WABT_BIG_ENDIAN) wasm2c stores linear memory byte-reversed: wasm address
// a..a+n lives at data_end - a - n, which makes multi-byte loads native. So 32-bit words read
// natively, but byte strings (paths, pixels, file data) must be copied in reverse.
#include "jg_core.h"
#include "btb.h"
#include "wasm-rt-impl.h"
#include "wasm-rt-exceptions.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>
#include <sys/stat.h>
#include <dirent.h>
#ifdef _WIN32
#include <direct.h>
#else
#include <unistd.h>
#endif

struct w2c_jg { int unused; };
struct w2c_wasi__snapshot__preview1 { int unused; };

static w2c_btb g_inst;
static struct w2c_jg g_jg;
static struct w2c_wasi__snapshot__preview1 g_wasi;
static int g_dead;
static char g_root[512];

// ---------------------------------------------------------------- memory

static wasm_rt_memory_t* mem(void) { return w2c_btb_memory(&g_inst); }

static int in_bounds(uint32_t addr, uint32_t n) { return (uint64_t)addr + n <= mem()->size; }

static uint32_t rd32(uint32_t addr) {
    uint32_t v;
#if WABT_BIG_ENDIAN
    memcpy(&v, mem()->data_end - addr - 4, 4);
#else
    memcpy(&v, mem()->data + addr, 4);
#endif
    return v;
}

static void wr32(uint32_t addr, uint32_t v) {
#if WABT_BIG_ENDIAN
    memcpy(mem()->data_end - addr - 4, &v, 4);
#else
    memcpy(mem()->data + addr, &v, 4);
#endif
}

static void wr64(uint32_t addr, uint64_t v) {
#if WABT_BIG_ENDIAN
    memcpy(mem()->data_end - addr - 8, &v, 8);
#else
    memcpy(mem()->data + addr, &v, 8);
#endif
}

static void wr8(uint32_t addr, uint8_t v) {
#if WABT_BIG_ENDIAN
    mem()->data_end[-(ptrdiff_t)addr - 1] = v;
#else
    mem()->data[addr] = v;
#endif
}

static void copy_out(void* dst, uint32_t addr, uint32_t n) {
#if WABT_BIG_ENDIAN
    const uint8_t* src = mem()->data_end - addr - n;
    uint8_t* d = (uint8_t*)dst;
    uint32_t i = 0;
    for (; i + 4 <= n; i += 4) {
        uint32_t v;
        memcpy(&v, src + n - 4 - i, 4);
        v = __builtin_bswap32(v);
        memcpy(d + i, &v, 4);
    }
    for (; i < n; i++) d[i] = src[n - 1 - i];
#else
    memcpy(dst, mem()->data + addr, n);
#endif
}

static void copy_in(uint32_t addr, const void* src, uint32_t n) {
#if WABT_BIG_ENDIAN
    uint8_t* d = mem()->data_end - addr - n;
    const uint8_t* s = (const uint8_t*)src;
    uint32_t i = 0;
    for (; i + 4 <= n; i += 4) {
        uint32_t v;
        memcpy(&v, s + i, 4);
        v = __builtin_bswap32(v);
        memcpy(d + n - 4 - i, &v, 4);
    }
    for (; i < n; i++) d[n - 1 - i] = s[i];
#else
    memcpy(mem()->data + addr, src, n);
#endif
}

// Words (floats/u32) out of wasm memory into a native array.
static uint32_t* words_out(uint32_t addr, uint32_t n) {
    if (!in_bounds(addr, n * 4)) return NULL;
    uint32_t* w = (uint32_t*)malloc(4 * (size_t)(n ? n : 1));
    if (!w) return NULL;
    for (uint32_t i = 0; i < n; i++) w[i] = rd32(addr + i * 4);
    return w;
}

// ---------------------------------------------------------------- jg imports

u32 w2c_jg_mesh_create(struct w2c_jg* jg, u32 verts, u32 nverts, u32 indices, u32 nidx) {
    (void)jg;
    uint32_t* v = words_out(verts, nverts * 12);
    uint32_t* idx = words_out(indices, nidx);
    uint32_t id = 0;
    if (v && idx) id = gfx_mesh_create((const JgVertex*)v, nverts, idx, nidx);
    free(v);
    free(idx);
    return id;
}

void w2c_jg_mesh_free(struct w2c_jg* jg, u32 id) { (void)jg; gfx_mesh_free(id); }

// Dynamic meshes (particles, lines, CPU skinning); nidx 0 = keep the indices (see jg_core.h).
u32 w2c_jg_mesh_update(struct w2c_jg* jg, u32 id, u32 verts, u32 nverts, u32 indices, u32 nidx) {
    (void)jg;
    uint32_t* v = words_out(verts, nverts * 12);
    uint32_t* idx = words_out(indices, nidx);
    uint32_t r = id;
    if (v && idx) r = gfx_mesh_update(id, (const JgVertex*)v, nverts, idx, nidx);
    free(v);
    free(idx);
    return r;
}

u32 w2c_jg_tex_create(struct w2c_jg* jg, u32 w, u32 h, u32 rgba, u32 mips, u32 clamp) {
    (void)jg;
    if (!in_bounds(rgba, w * h * 4)) return 0;
    uint8_t* p = (uint8_t*)malloc((size_t)w * h * 4 + 1);
    if (!p) return 0;
    copy_out(p, rgba, w * h * 4);
    uint32_t id = gfx_tex_create(w, h, p, mips, clamp);
    free(p);
    return id;
}

void w2c_jg_tex_free(struct w2c_jg* jg, u32 id) { (void)jg; gfx_tex_free(id); }

// Render targets (jg_core.h gfx_rt_*): RenderTexture, Texture2D.ReadPixels.
u32 w2c_jg_rt_create(struct w2c_jg* jg, u32 w, u32 h, u32 flags) { (void)jg; return gfx_rt_create(w, h, flags); }

void w2c_jg_tex_flags(struct w2c_jg* jg, u32 id, u32 flags) { (void)jg; gfx_tex_flags(id, flags); }

u32 w2c_jg_rt_read(struct w2c_jg* jg, u32 id, u32 x, u32 y, u32 w, u32 h, u32 out) {
    (void)jg;
    if (!w || !h || w > 8192 || h > 8192 || !in_bounds(out, w * h * 4)) return 0;
    uint8_t* p = (uint8_t*)malloc((size_t)w * h * 4);
    if (!p) return 0;
    int ok = gfx_rt_read(id, x, y, w, h, p);
    if (ok) copy_in(out, p, w * h * 4);
    free(p);
    return ok ? 1 : 0;
}

void w2c_jg_frame(struct w2c_jg* jg, u32 cmds, u32 nwords) {
    (void)jg;
    uint32_t* c = words_out(cmds, nwords);
    if (!c) return;
    gfx_frame(c, nwords);
    free(c);
}

void w2c_jg_log(struct w2c_jg* jg, u32 level, u32 msg, u32 len) {
    (void)jg;
    if (!in_bounds(msg, len)) return;
    char* s = (char*)malloc(len + 1);
    if (!s) return;
    copy_out(s, msg, len);
    s[len] = 0;
    plat_log((int)level, s);
    free(s);
}

f64 w2c_jg_time(struct w2c_jg* jg) { (void)jg; return (double)plat_time_ns() / 1e9; }

// Unity's exception tolerance (core engine/guard.rs): the core calls jg.guard_call() around one script
// message / coroutine step / callback; this calls back into the core's jg_guard_entry export, which runs
// it. A Rust panic in it (release = panic=abort: the panic hook logs the message, then `unreachable`) or
// any other trap longjmps back here instead of to the outer TRY: the wasm shadow stack pointer and the
// call depth are put back, and the core gets the trap code and carries on with the next message. The
// skipped Rust frames run no destructors (their heap memory leaks, like Unity's abandoned locals).
// Nesting (a guarded message instantiating objects whose Awake is guarded) keeps a copy of the outer
// jump buffer on this C stack.
u32 w2c_jg_guard_call(struct w2c_jg* jg) {
    (void)jg;
    wasm_rt_jmp_buf saved;
    memcpy(&saved, &g_wasm_rt_jmp_buf, sizeof(saved));
    WASM_RT_UNWIND_TARGET* volatile saved_unwind = wasm_rt_get_unwind_target();
    volatile u32 sp = g_inst.w2c_0x5F_stack_pointer;
#if WASM_RT_STACK_DEPTH_COUNT
    volatile uint32_t depth = wasm_rt_call_stack_depth;
    volatile uint32_t saved_depth = wasm_rt_saved_call_stack_depth;
#endif
    volatile u32 result = 0;
    wasm_rt_trap_t trap = (wasm_rt_trap_t)wasm_rt_impl_try();
    if (trap == WASM_RT_TRAP_NONE) {
        w2c_btb_jg_guard_entry(&g_inst);
    } else {
        g_inst.w2c_0x5F_stack_pointer = sp;
        result = (u32)trap;
    }
#if WASM_RT_STACK_DEPTH_COUNT
    wasm_rt_call_stack_depth = depth;
    wasm_rt_saved_call_stack_depth = saved_depth;
#endif
    wasm_rt_set_unwind_target(saved_unwind);
    memcpy(&g_wasm_rt_jmp_buf, &saved, sizeof(saved));
    return result;
}

// ---------------------------------------------------------------- WASI (from ruffle-wiiu rw_core.c)

enum {
    WASI_ESUCCESS = 0, WASI_EBADF = 8, WASI_EEXIST = 20, WASI_EINVAL = 28, WASI_EIO = 29,
    WASI_EISDIR = 31, WASI_ENOENT = 44, WASI_ENOSYS = 52, WASI_ENOTDIR = 54
};
enum { FT_DIRECTORY = 3, FT_REGULAR = 4 };
enum { O_CREAT_ = 1, O_DIRECTORY_ = 2, O_EXCL_ = 4, O_TRUNC_ = 8 };
#define RIGHT_FD_WRITE (1ull << 6)
#define PREOPEN_FD 3
#define MAX_FDS 64

typedef struct {
    int used;
    int is_dir;
    FILE* f;
    char path[512];
    // Read-only file or folder from the pack appended to the exe (single-file PC build): pack = 1.
    int pack;
    uint64_t poff, psize, ppos;
} Fd;

static Fd g_fds[MAX_FDS];

static Fd* get_fd(u32 fd) {
    if (fd >= MAX_FDS || !g_fds[fd].used) return NULL;
    return &g_fds[fd];
}

// ---------------------------------------------------------------- pack (files appended to the exe)
// Layout at the end of the file: [file bytes...][index][footer]. Index entry: u16 name length, name (path
// from the root, '/' separators, e.g. "data/btb1.pak"), u64 offset, u64 size (little endian). Footer (24
// bytes): u64 index offset, u32 count, u32 0, "BTBPACK1". Files on disk win over the pack (saves, logs).

typedef struct { char* name; uint64_t off, size; } PackEnt;
static PackEnt* g_pack;
static uint32_t g_npack;
static FILE* g_packf;

#ifdef _WIN32
#define PACK_SEEK(f, o) _fseeki64(f, (long long)(o), SEEK_SET)
#else
#define PACK_SEEK(f, o) fseeko(f, (off_t)(o), SEEK_SET)
#endif

static uint64_t le64(const uint8_t* p) { uint64_t v = 0; for (int i = 7; i >= 0; i--) v = (v << 8) | p[i]; return v; }

int jg_core_pack_open(const char* file) {
    FILE* f = fopen(file, "rb");
    if (!f) return 0;
    uint8_t foot[24];
#ifdef _WIN32
    _fseeki64(f, -24, SEEK_END);
#else
    fseeko(f, -24, SEEK_END);
#endif
    if (fread(foot, 1, 24, f) != 24 || memcmp(foot + 16, "BTBPACK1", 8) != 0) { fclose(f); return 0; }
    uint64_t ioff = le64(foot);
    uint32_t n = (uint32_t)le64(foot + 8);
    PackEnt* ents = (PackEnt*)calloc(n ? n : 1, sizeof(PackEnt));
    if (!ents || PACK_SEEK(f, ioff) != 0) { free(ents); fclose(f); return 0; }
    for (uint32_t i = 0; i < n; i++) {
        uint8_t h[2];
        if (fread(h, 1, 2, f) != 2) { n = i; break; }
        uint32_t len = h[0] | (h[1] << 8);
        ents[i].name = (char*)malloc(len + 1);
        uint8_t v[16];
        if (!ents[i].name || fread(ents[i].name, 1, len, f) != len || fread(v, 1, 16, f) != 16) { n = i; break; }
        ents[i].name[len] = 0;
        ents[i].off = le64(v);
        ents[i].size = le64(v + 8);
    }
    g_pack = ents;
    g_npack = n;
    g_packf = f;
    return (int)n;
}

// Host path (g_root + "/" + rel) -> the pack's name for it ("" = the root itself), or NULL if outside the root.
static const char* pack_key(const char* path) {
    size_t n = strlen(g_root);
    if (strncmp(path, g_root, n) != 0) return NULL;
    const char* k = path + n;
    for (;;) {
        if (k[0] == '/') { k++; continue; }
        if (k[0] == '.' && k[1] == '/') { k += 2; continue; }
        if (k[0] == '.' && k[1] == 0) { k++; continue; }
        break;
    }
    return k;
}

static PackEnt* pack_file(const char* path) {
    const char* k = g_npack ? pack_key(path) : NULL;
    if (!k || !*k) return NULL;
    for (uint32_t i = 0; i < g_npack; i++)
        if (strcmp(g_pack[i].name, k) == 0) return &g_pack[i];
    return NULL;
}

static int pack_dir(const char* path) {
    const char* k = g_npack ? pack_key(path) : NULL;
    if (!k) return 0;
    size_t n = strlen(k);
    if (n == 0) return 1;
    for (uint32_t i = 0; i < g_npack; i++)
        if (strncmp(g_pack[i].name, k, n) == 0 && g_pack[i].name[n] == '/') return 1;
    return 0;
}

u32 w2c_wasi__snapshot__preview1_fd_prestat_get(struct w2c_wasi__snapshot__preview1* w, u32 fd, u32 buf) {
    (void)w;
    if (fd != PREOPEN_FD) return WASI_EBADF;
    wr8(buf, 0);
    wr32(buf + 4, 1);
    return WASI_ESUCCESS;
}

u32 w2c_wasi__snapshot__preview1_fd_prestat_dir_name(struct w2c_wasi__snapshot__preview1* w, u32 fd, u32 path, u32 len) {
    (void)w;
    if (fd != PREOPEN_FD) return WASI_EBADF;
    if (len >= 1) wr8(path, '/');
    return WASI_ESUCCESS;
}

static int has_parent_part(const char* p) {
    for (const char* s = p; (s = strstr(s, "..")) != NULL; s += 2)
        if ((s == p || s[-1] == '/') && (s[2] == 0 || s[2] == '/')) return 1;
    return 0;
}

u32 w2c_wasi__snapshot__preview1_path_open(struct w2c_wasi__snapshot__preview1* w, u32 dirfd, u32 dirflags,
                                           u32 path, u32 path_len, u32 oflags, u64 rights, u64 rights_inh,
                                           u32 fdflags, u32 fd_out) {
    (void)w; (void)dirflags; (void)rights_inh; (void)fdflags;
    Fd* dir = get_fd(dirfd);
    if (!dir || !dir->is_dir) return WASI_EBADF;
    if (path_len > 400 || !in_bounds(path, path_len)) return WASI_EINVAL;
    char rel[512];
    copy_out(rel, path, path_len);
    rel[path_len] = 0;
    if (has_parent_part(rel)) return WASI_ENOENT;
    u32 slot = 0;
    for (u32 i = PREOPEN_FD + 1; i < MAX_FDS; i++) {
        if (!g_fds[i].used) { slot = i; break; }
    }
    if (!slot) return WASI_EIO;
    Fd* fd = &g_fds[slot];
    memset(fd, 0, sizeof(*fd));
    snprintf(fd->path, sizeof(fd->path), "%s/%s", dir->path, rel);
    size_t plen = strlen(fd->path);
    while (plen > 1 && (fd->path[plen - 1] == '/' || fd->path[plen - 1] == '.')) fd->path[--plen] = 0;
    struct stat st;
    int exists = stat(fd->path, &st) == 0;
    int write_wanted = (rights & RIGHT_FD_WRITE) != 0 && ((oflags & (O_CREAT_ | O_TRUNC_)) != 0);
    PackEnt* pe = exists ? NULL : pack_file(fd->path);
    if (!exists && pe && !write_wanted && !(oflags & O_DIRECTORY_)) {
        fd->pack = 1;
        fd->poff = pe->off;
        fd->psize = pe->size;
    } else if (!exists && !pe && pack_dir(fd->path)) {
        fd->is_dir = 1;
    } else if (exists && S_ISDIR(st.st_mode)) {
        fd->is_dir = 1;
    } else if (oflags & O_DIRECTORY_) {
        return exists ? WASI_ENOTDIR : WASI_ENOENT;
    } else {
        if (exists && (oflags & O_EXCL_)) return WASI_EEXIST;
        int write = (rights & RIGHT_FD_WRITE) != 0;
        const char* mode = "rb";
        if (write) mode = (!exists || (oflags & O_TRUNC_)) ? ((oflags & O_CREAT_) || exists ? "wb" : NULL) : "r+b";
        if (!mode) return WASI_ENOENT;
        fd->f = fopen(fd->path, mode);
        if (!fd->f) return WASI_ENOENT;
    }
    fd->used = 1;
    wr32(fd_out, slot);
    return WASI_ESUCCESS;
}

// fd_readdir (Rust std::fs::read_dir: Directory.GetFiles in the game). Entries "." and ".." are skipped;
// cookie = index of the next entry. Each entry: d_next u64, d_ino u64, d_namlen u32, d_type u8, 3 pad, name.
// A partly written last entry (bufused == buf_len) tells the caller to read again with a bigger buffer.
u32 w2c_wasi__snapshot__preview1_fd_readdir(struct w2c_wasi__snapshot__preview1* w, u32 fd, u32 buf, u32 buf_len,
                                            u64 cookie, u32 bufused_out) {
    (void)w;
    Fd* d = get_fd(fd);
    if (!d || !d->is_dir) return WASI_EBADF;
    if (!in_bounds(buf, buf_len)) return WASI_EINVAL;
    // Entries: the folder on disk, then the pack's children of it that are not on disk.
    typedef struct { char name[256]; uint8_t type; } Ent;
    Ent* ents = NULL;
    u32 nents = 0, cap = 0;
    DIR* dir = opendir(d->path);
    const char* pk = g_npack ? pack_key(d->path) : NULL;
    if (!dir && !(pk && pack_dir(d->path))) return WASI_ENOENT;
    if (dir) {
        struct dirent* e;
        while ((e = readdir(dir)) != NULL) {
            if (strcmp(e->d_name, ".") == 0 || strcmp(e->d_name, "..") == 0) continue;
            if (nents == cap) { cap = cap ? cap * 2 : 64; ents = (Ent*)realloc(ents, cap * sizeof(Ent)); }
            char full[1100];
            snprintf(full, sizeof(full), "%s/%s", d->path, e->d_name);
            struct stat st;
            ents[nents].type = stat(full, &st) == 0 ? (S_ISDIR(st.st_mode) ? FT_DIRECTORY : FT_REGULAR) : 0;
            snprintf(ents[nents].name, sizeof(ents[nents].name), "%s", e->d_name);
            nents++;
        }
        closedir(dir);
    }
    if (pk) {
        size_t kl = strlen(pk);
        for (u32 i = 0; i < g_npack; i++) {
            const char* nm = g_pack[i].name;
            if (kl && (strncmp(nm, pk, kl) != 0 || nm[kl] != '/')) continue;
            const char* rest = nm + (kl ? kl + 1 : 0);
            const char* slash = strchr(rest, '/');
            size_t cl = slash ? (size_t)(slash - rest) : strlen(rest);
            if (cl == 0 || cl >= 256) continue;
            int dup = 0;
            for (u32 j = 0; j < nents && !dup; j++) dup = strlen(ents[j].name) == cl && strncmp(ents[j].name, rest, cl) == 0;
            if (dup) continue;
            if (nents == cap) { cap = cap ? cap * 2 : 64; ents = (Ent*)realloc(ents, cap * sizeof(Ent)); }
            memcpy(ents[nents].name, rest, cl);
            ents[nents].name[cl] = 0;
            ents[nents].type = slash ? FT_DIRECTORY : FT_REGULAR;
            nents++;
        }
    }
    u32 used = 0;
    u64 index = 0;
    for (u32 ei = 0; ei < nents && used < buf_len; ei++) {
        Ent* e = &ents[ei];
        if (index++ < cookie) continue;
        uint8_t type = e->type;
        uint32_t nlen = (uint32_t)strlen(e->name);
        uint8_t hdr[24];
        memset(hdr, 0, sizeof(hdr));
        uint64_t next = index;
        for (int i = 0; i < 8; i++) hdr[i] = (uint8_t)(next >> (8 * i));
        for (int i = 0; i < 8; i++) hdr[8 + i] = (uint8_t)((index) >> (8 * i)); // d_ino: any non-zero value
        for (int i = 0; i < 4; i++) hdr[16 + i] = (uint8_t)(nlen >> (8 * i));
        hdr[20] = type;
        u32 n = buf_len - used < 24 ? buf_len - used : 24;
        copy_in(buf + used, hdr, n);
        used += n;
        if (used >= buf_len) break;
        n = buf_len - used < nlen ? buf_len - used : nlen;
        copy_in(buf + used, e->name, n);
        used += n;
    }
    free(ents);
    wr32(bufused_out, used);
    return WASI_ESUCCESS;
}

static int host_path(u32 dirfd, u32 path, u32 path_len, char* out, size_t n) {
    Fd* dir = get_fd(dirfd);
    if (!dir || !dir->is_dir || path_len > 400 || !in_bounds(path, path_len)) return 0;
    char rel[512];
    copy_out(rel, path, path_len);
    rel[path_len] = 0;
    if (has_parent_part(rel)) return 0;
    snprintf(out, n, "%s/%s", dir->path, rel);
    size_t len = strlen(out);
    while (len > 1 && out[len - 1] == '/') out[--len] = 0;
    return 1;
}

u32 w2c_wasi__snapshot__preview1_path_create_directory(struct w2c_wasi__snapshot__preview1* w, u32 dirfd, u32 path, u32 path_len) {
    (void)w;
    char p[600];
    if (!host_path(dirfd, path, path_len, p, sizeof(p))) return WASI_EINVAL;
    struct stat st;
    if (stat(p, &st) == 0) return WASI_EEXIST;
#ifdef _WIN32
    int r = mkdir(p);
#else
    int r = mkdir(p, 0777);
#endif
    return r == 0 ? WASI_ESUCCESS : WASI_ENOENT;
}

u32 w2c_wasi__snapshot__preview1_path_unlink_file(struct w2c_wasi__snapshot__preview1* w, u32 dirfd, u32 path, u32 path_len) {
    (void)w;
    char p[600];
    if (!host_path(dirfd, path, path_len, p, sizeof(p))) return WASI_EINVAL;
    return remove(p) == 0 ? WASI_ESUCCESS : WASI_ENOENT;
}

u32 w2c_wasi__snapshot__preview1_path_remove_directory(struct w2c_wasi__snapshot__preview1* w, u32 dirfd, u32 path, u32 path_len) {
    (void)w;
    char p[600];
    if (!host_path(dirfd, path, path_len, p, sizeof(p))) return WASI_EINVAL;
    return rmdir(p) == 0 ? WASI_ESUCCESS : WASI_ENOENT;
}

u32 w2c_wasi__snapshot__preview1_path_rename(struct w2c_wasi__snapshot__preview1* w, u32 fd, u32 old_path, u32 old_len,
                                             u32 new_fd, u32 new_path, u32 new_len) {
    (void)w;
    char a[600], b[600];
    if (!host_path(fd, old_path, old_len, a, sizeof(a)) || !host_path(new_fd, new_path, new_len, b, sizeof(b))) return WASI_EINVAL;
    remove(b);
    return rename(a, b) == 0 ? WASI_ESUCCESS : WASI_ENOENT;
}

u32 w2c_wasi__snapshot__preview1_fd_seek(struct w2c_wasi__snapshot__preview1* w, u32 fd, u64 offset, u32 whence, u32 newoffset) {
    (void)w;
    Fd* f = get_fd(fd);
    if (f && f->pack) {
        int64_t base = whence == 1 ? (int64_t)f->ppos : whence == 2 ? (int64_t)f->psize : 0;
        int64_t p = base + (int64_t)offset;
        if (p < 0) return WASI_EINVAL;
        f->ppos = (uint64_t)p;
        wr64(newoffset, f->ppos);
        return WASI_ESUCCESS;
    }
    if (!f || !f->f) return WASI_EBADF;
    int how = whence == 1 ? SEEK_CUR : whence == 2 ? SEEK_END : SEEK_SET;
    if (fseek(f->f, (long)(int64_t)offset, how) != 0) return WASI_EINVAL;
    long pos = ftell(f->f);
    wr32(newoffset, (u32)pos);
    wr32(newoffset + 4, 0);
    return WASI_ESUCCESS;
}

u32 w2c_wasi__snapshot__preview1_fd_fdstat_set_flags(struct w2c_wasi__snapshot__preview1* w, u32 fd, u32 flags) {
    (void)w; (void)flags;
    return get_fd(fd) ? WASI_ESUCCESS : WASI_EBADF;
}

static void write_filestat(u32 buf, int is_dir, const struct stat* st) {
    for (u32 i = 0; i < 64; i++) wr8(buf + i, 0);
    wr8(buf + 16, is_dir ? FT_DIRECTORY : FT_REGULAR);
    wr64(buf + 24, 1);
    wr64(buf + 32, (u64)st->st_size);
    u64 t = (u64)st->st_mtime * 1000000000ull;
    wr64(buf + 40, t);
    wr64(buf + 48, t);
    wr64(buf + 56, t);
}

u32 w2c_wasi__snapshot__preview1_path_filestat_get(struct w2c_wasi__snapshot__preview1* w, u32 dirfd, u32 flags,
                                                   u32 path, u32 path_len, u32 buf) {
    (void)w; (void)flags;
    char p[600];
    if (!host_path(dirfd, path, path_len, p, sizeof(p))) return WASI_EINVAL;
    struct stat st;
    if (stat(p, &st) != 0) {
        PackEnt* pe = pack_file(p);
        if (!pe && !pack_dir(p)) return WASI_ENOENT;
        memset(&st, 0, sizeof(st));
        st.st_size = pe ? (off_t)pe->size : 0;
        write_filestat(buf, pe == NULL, &st);
        return WASI_ESUCCESS;
    }
    write_filestat(buf, S_ISDIR(st.st_mode), &st);
    return WASI_ESUCCESS;
}

u32 w2c_wasi__snapshot__preview1_fd_close(struct w2c_wasi__snapshot__preview1* w, u32 fd) {
    (void)w;
    Fd* f = get_fd(fd);
    if (!f || fd == PREOPEN_FD) return WASI_EBADF;
    if (f->f) fclose(f->f);
    memset(f, 0, sizeof(*f));
    return WASI_ESUCCESS;
}

u32 w2c_wasi__snapshot__preview1_fd_read(struct w2c_wasi__snapshot__preview1* w, u32 fd, u32 iovs, u32 iovs_len, u32 nread) {
    (void)w;
    Fd* f = get_fd(fd);
    if (!f) return WASI_EBADF;
    if (f->is_dir) return WASI_EISDIR;
    static uint8_t chunk[64 * 1024];
    if (f->pack) {
        u32 total = 0;
        for (u32 i = 0; i < iovs_len; i++) {
            u32 buf = rd32(iovs + i * 8), len = rd32(iovs + i * 8 + 4);
            if (!in_bounds(buf, len)) return WASI_EINVAL;
            u64 left = f->ppos < f->psize ? f->psize - f->ppos : 0;
            u32 want_all = len < left ? len : (u32)left;
            u32 done = 0;
            if (want_all && PACK_SEEK(g_packf, f->poff + f->ppos) != 0) return WASI_EIO;
            while (done < want_all) {
                u32 want = want_all - done < sizeof(chunk) ? want_all - done : (u32)sizeof(chunk);
                size_t got = fread(chunk, 1, want, g_packf);
                copy_in(buf + done, chunk, (u32)got);
                done += (u32)got;
                if (got < want) break;
            }
            f->ppos += done;
            total += done;
            if (done < len) break;
        }
        wr32(nread, total);
        return WASI_ESUCCESS;
    }
    if (!f->f) return WASI_EBADF;
    u32 total = 0;
    for (u32 i = 0; i < iovs_len; i++) {
        u32 buf = rd32(iovs + i * 8), len = rd32(iovs + i * 8 + 4);
        if (!in_bounds(buf, len)) return WASI_EINVAL;
        u32 done = 0;
        while (done < len) {
            u32 want = len - done < sizeof(chunk) ? len - done : (u32)sizeof(chunk);
            size_t got = fread(chunk, 1, want, f->f);
            copy_in(buf + done, chunk, (u32)got);
            done += (u32)got;
            if (got < want) break;
        }
        total += done;
        if (done < len) break;
    }
    wr32(nread, total);
    return WASI_ESUCCESS;
}

u32 w2c_wasi__snapshot__preview1_fd_write(struct w2c_wasi__snapshot__preview1* w, u32 fd, u32 iovs, u32 iovs_len, u32 nwritten) {
    (void)w;
    u32 total = 0;
    for (u32 i = 0; i < iovs_len; i++) {
        u32 buf = rd32(iovs + i * 8), len = rd32(iovs + i * 8 + 4);
        if (!in_bounds(buf, len)) return WASI_EINVAL;
        char* tmp = (char*)malloc(len + 1);
        if (!tmp) return WASI_EIO;
        copy_out(tmp, buf, len);
        tmp[len] = 0;
        if (fd == 1 || fd == 2) {
            plat_log(fd == 2 ? 1 : 2, tmp);
        } else {
            Fd* f = get_fd(fd);
            if (!f || !f->f) { free(tmp); return WASI_EBADF; }
            fwrite(tmp, 1, len, f->f);
        }
        free(tmp);
        total += len;
    }
    wr32(nwritten, total);
    return WASI_ESUCCESS;
}

u32 w2c_wasi__snapshot__preview1_fd_fdstat_get(struct w2c_wasi__snapshot__preview1* w, u32 fd, u32 buf) {
    (void)w;
    u8 type;
    if (fd <= 2) type = 2;
    else {
        Fd* f = get_fd(fd);
        if (!f) return WASI_EBADF;
        type = f->is_dir ? FT_DIRECTORY : FT_REGULAR;
    }
    for (u32 i = 0; i < 24; i++) wr8(buf + i, 0);
    wr8(buf, type);
    wr64(buf + 8, ~0ull);
    wr64(buf + 16, ~0ull);
    return WASI_ESUCCESS;
}

u32 w2c_wasi__snapshot__preview1_fd_filestat_get(struct w2c_wasi__snapshot__preview1* w, u32 fd, u32 buf) {
    (void)w;
    Fd* f = get_fd(fd);
    if (!f) return WASI_EBADF;
    struct stat st;
    if (stat(f->path, &st) != 0) {
        if (!f->pack && !f->is_dir) return WASI_EIO;
        memset(&st, 0, sizeof(st));
        st.st_size = f->pack ? (off_t)f->psize : 0;
    }
    write_filestat(buf, f->is_dir, &st);
    return WASI_ESUCCESS;
}

// Environment (jg_core_set_env), e.g. JG_BOOT for the core's DEV boot dispatcher.
#define MAX_ENV 8
static char g_env[MAX_ENV][256];
static int g_nenv;

void jg_core_set_env(const char* kv) {
    if (!kv || g_nenv >= MAX_ENV) return;
    snprintf(g_env[g_nenv++], sizeof(g_env[0]), "%s", kv);
}

u32 w2c_wasi__snapshot__preview1_environ_sizes_get(struct w2c_wasi__snapshot__preview1* w, u32 count, u32 size) {
    (void)w;
    u32 total = 0;
    for (int i = 0; i < g_nenv; i++) total += (u32)strlen(g_env[i]) + 1;
    wr32(count, (u32)g_nenv);
    wr32(size, total);
    return WASI_ESUCCESS;
}

u32 w2c_wasi__snapshot__preview1_environ_get(struct w2c_wasi__snapshot__preview1* w, u32 env, u32 buf) {
    (void)w;
    for (int i = 0; i < g_nenv; i++) {
        u32 n = (u32)strlen(g_env[i]) + 1;
        if (!in_bounds(buf, n) || !in_bounds(env + i * 4, 4)) return WASI_EINVAL;
        wr32(env + i * 4, buf);
        copy_in(buf, g_env[i], n);
        buf += n;
    }
    return WASI_ESUCCESS;
}

u32 w2c_wasi__snapshot__preview1_clock_time_get(struct w2c_wasi__snapshot__preview1* w, u32 id, u64 precision, u32 out) {
    (void)w; (void)id; (void)precision;
    wr64(out, plat_time_ns());
    return WASI_ESUCCESS;
}

u32 w2c_wasi__snapshot__preview1_random_get(struct w2c_wasi__snapshot__preview1* w, u32 buf, u32 len) {
    (void)w;
    if (!in_bounds(buf, len)) return WASI_EINVAL;
    uint8_t* tmp = (uint8_t*)malloc(len + 1);
    if (!tmp) return WASI_EIO;
    plat_random(tmp, len);
    copy_in(buf, tmp, len);
    free(tmp);
    return WASI_ESUCCESS;
}

u32 w2c_wasi__snapshot__preview1_sched_yield(struct w2c_wasi__snapshot__preview1* w) {
    (void)w;
    return WASI_ESUCCESS;
}

void w2c_wasi__snapshot__preview1_proc_exit(struct w2c_wasi__snapshot__preview1* w, u32 code) {
    (void)w;
    char msg[64];
    snprintf(msg, sizeof(msg), "proc_exit(%u)", code);
    plat_log(0, msg);
    wasm_rt_trap(WASM_RT_TRAP_UNREACHABLE);
}

// ---------------------------------------------------------------- exports

static void log_trap(wasm_rt_trap_t trap) {
    char m[200];
    snprintf(m, sizeof(m), "wasm trap: %s (memory %u KB)", wasm_rt_strerror(trap), (unsigned)(mem()->size >> 10));
    plat_log(0, m);
}

#define TRY(fail)                                                    \
    if (g_dead) return fail;                                         \
    {                                                                \
        wasm_rt_trap_t trap_ = (wasm_rt_trap_t)wasm_rt_impl_try();   \
        if (trap_) {                                                 \
            log_trap(trap_);                                         \
            g_dead = 1;                                              \
            return fail;                                             \
        }                                                            \
    }

static uint32_t g_input_addr, g_audio_buf, g_audio_buf_frames;

int jg_core_init(const char* root) {
    snprintf(g_root, sizeof(g_root), "%s", root);
    size_t n = strlen(g_root);
    while (n > 0 && g_root[n - 1] == '/') g_root[--n] = 0;
    memset(g_fds, 0, sizeof(g_fds));
    for (int i = 0; i < 3; i++) g_fds[i].used = 1;
    g_fds[PREOPEN_FD].used = 1;
    g_fds[PREOPEN_FD].is_dir = 1;
    snprintf(g_fds[PREOPEN_FD].path, sizeof(g_fds[PREOPEN_FD].path), "%s", g_root);
    wasm_rt_init();
    g_dead = 0;
    TRY(-1);
    wasm2c_btb_instantiate(&g_inst, &g_jg, &g_wasi);
    return 0;
}

// Local time minus UTC in seconds (DST included), for DateTime.Now: the core's clock is UTC (WASI has no
// time zone). 0 where the C library has no zone data (Wii U newlib: localtime == gmtime).
static int32_t utc_offset_secs(void) {
    time_t now = time(NULL);
    struct tm lt = *localtime(&now);
    struct tm gt = *gmtime(&now);
    gt.tm_isdst = lt.tm_isdst;  // mktime reads gt as local time: now - mktime(gt) is the offset
    time_t g = mktime(&gt);
    if (g == (time_t)-1) return 0;
    return (int32_t)difftime(now, g);
}

int jg_core_start(uint32_t tv_w, uint32_t tv_h) {
    TRY(-1);
    w2c_btb_jg_set_utc_offset(&g_inst, (uint32_t)utc_offset_secs());
    g_input_addr = w2c_btb_jg_input_ptr(&g_inst);
    return (int)w2c_btb_jg_start(&g_inst, tv_w, tv_h);
}

int jg_core_tick(double dt_s, const JgInput* in) {
    TRY(0);
    // JgInput is all 4-byte words, written as words so the byte-reversed memory reads them natively.
    const uint32_t* w = (const uint32_t*)in;
    for (uint32_t i = 0; i < sizeof(JgInput) / 4; i++) wr32(g_input_addr + i * 4, w[i]);
    return (int)w2c_btb_jg_tick(&g_inst, dt_s);
}

uint32_t jg_core_host_settings(void) {
    TRY(0);
    return w2c_btb_jg_host_settings(&g_inst);
}

uint32_t jg_core_photo_request(void) {
    TRY(0);
    return w2c_btb_jg_photo_request(&g_inst);
}

void jg_core_photo_done(uint32_t kind, int ok) {
    TRY();
    w2c_btb_jg_photo_done(&g_inst, kind, ok ? 1u : 0u);
}

void jg_core_render(void) {
    TRY();
    w2c_btb_jg_render(&g_inst);
}

void jg_core_audio(int16_t* out, uint32_t frames) {
    memset(out, 0, (size_t)frames * 4);
    TRY();
    if (frames > g_audio_buf_frames) {
        g_audio_buf = w2c_btb_jg_audio_buffer(&g_inst, frames);
        g_audio_buf_frames = frames;
    }
    w2c_btb_jg_audio_mix(&g_inst, g_audio_buf, frames);
    for (uint32_t i = 0; i < frames; i++) {
        uint32_t v = rd32(g_audio_buf + i * 4);
        out[i * 2] = (int16_t)(v & 0xffff);
        out[i * 2 + 1] = (int16_t)(v >> 16);
    }
}

void jg_core_ext_input(const JgExtInput* e) {
    TRY();
    uint32_t addr = w2c_btb_jg_ext_input_ptr(&g_inst);
    // All 4-byte words, written as words (see jg_core_tick).
    const uint32_t* w = (const uint32_t*)e;
    for (uint32_t i = 0; i < sizeof(JgExtInput) / 4; i++) wr32(addr + i * 4, w[i]);
}

void jg_core_app_pause(int pause) {
    TRY();
    w2c_btb_jg_app_pause(&g_inst, pause ? 1u : 0u);
}

void jg_core_app_focus(int focus) {
    TRY();
    w2c_btb_jg_app_focus(&g_inst, focus ? 1u : 0u);
}

int jg_core_dead(void) { return g_dead; }

// Collection: run another game in place (the launcher picked one, or a game quit back to the launcher). The
// old core gets OnApplicationQuit (saves), then a brand-new core instance boots `boot`: every engine and game
// static starts clean, like a separate app launch, and the GPU objects of the old one are freed.
int jg_core_reboot(const char* boot, uint32_t tv_w, uint32_t tv_h) {
    jg_core_quit();
    wasm2c_btb_free(&g_inst);
    memset(&g_inst, 0, sizeof(g_inst));
    for (int i = 0; i < MAX_FDS; i++) {
        if (g_fds[i].used && g_fds[i].f) fclose(g_fds[i].f);
    }
    gfx_reset();
    g_input_addr = g_audio_buf = g_audio_buf_frames = 0;
    char kv[256];
    snprintf(kv, sizeof(kv), "JG_BOOT=%s", boot);
    int found = 0;
    for (int i = 0; i < g_nenv; i++) {
        if (!strncmp(g_env[i], "JG_BOOT=", 8)) { snprintf(g_env[i], sizeof(g_env[0]), "%s", kv); found = 1; }
    }
    if (!found) jg_core_set_env(kv);
    memset(g_fds, 0, sizeof(g_fds));
    for (int i = 0; i < 3; i++) g_fds[i].used = 1;
    g_fds[PREOPEN_FD].used = 1;
    g_fds[PREOPEN_FD].is_dir = 1;
    snprintf(g_fds[PREOPEN_FD].path, sizeof(g_fds[PREOPEN_FD].path), "%s", g_root);
    g_dead = 0;
    {
        wasm_rt_trap_t trap = (wasm_rt_trap_t)wasm_rt_impl_try();
        if (trap) { log_trap(trap); g_dead = 1; return -1; }
        wasm2c_btb_instantiate(&g_inst, &g_jg, &g_wasi);
    }
    return jg_core_start(tv_w, tv_h) != 0 ? 0 : -1;
}

void jg_core_quit(void) {
    if (g_dead) return;
    TRY();
    w2c_btb_jg_quit(&g_inst);
}

int jg_core_kbd_request(char* out, uint32_t cap) {
    TRY(-1);
    int32_t n = (int32_t)w2c_btb_jg_kbd_request(&g_inst);
    if (n < 0) return -1;
    uint32_t addr = w2c_btb_jg_kbd_buffer(&g_inst, (uint32_t)n);
    uint32_t c = (uint32_t)n < cap ? (uint32_t)n : (cap ? cap - 1 : 0);
    if (out && cap) {
        if (in_bounds(addr, c)) copy_out(out, addr, c);
        out[c] = 0;
    }
    return n;
}

int jg_core_kbd_info(uint32_t* limit, uint32_t* content_type, int* multi_line, char* hint, uint32_t cap) {
    TRY(0);
    uint32_t v = w2c_btb_jg_kbd_info(&g_inst);
    if (hint && cap) hint[0] = 0;
    if (v == 0xFFFFFFFFu) return 0;
    if (limit) *limit = v & 0xFFFF;
    if (content_type) *content_type = (v >> 16) & 0xFF;
    if (multi_line) *multi_line = (int)((v >> 24) & 1);
    int32_t n = (int32_t)w2c_btb_jg_kbd_hint(&g_inst);
    if (n > 0 && hint && cap) {
        uint32_t addr = w2c_btb_jg_kbd_hint_buffer(&g_inst);
        uint32_t c = (uint32_t)n < cap ? (uint32_t)n : cap - 1;
        if (in_bounds(addr, c)) copy_out(hint, addr, c);
        hint[c] = 0;
    }
    return 1;
}

void jg_core_kbd_done(const char* text, int ok) {
    TRY();
    uint32_t n = text ? (uint32_t)strlen(text) : 0;
    uint32_t addr = w2c_btb_jg_kbd_buffer(&g_inst, n);
    if (n && in_bounds(addr, n)) copy_in(addr, text, n);
    w2c_btb_jg_kbd_done(&g_inst, n, ok ? 1u : 0u);
}
