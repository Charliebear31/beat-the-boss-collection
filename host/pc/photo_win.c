// BTB2 custom boss photo on PC (collection port, user request 2026-12-16 "make sure this works with pc
// camera"). The phones' Java plugin took a camera photo or picked one from the album; here:
//   pc_photo_camera: the webcam (Media Foundation) in a preview window; click / Space / Enter takes the photo,
//                    Esc or closing the window cancels.
//   pc_photo_album:  a Windows open-file dialog; the picture is decoded with WIC.
// Both return RGBA rows bottom-up (write_png's order), at most PHOTO_MAX pixels on the long side, or NULL.
#define COBJMACROS
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <commdlg.h>
#include <mfapi.h>
#include <mfidl.h>
#include <mfreadwrite.h>
#include <wincodec.h>
#include <SDL.h>
#include <SDL_syswm.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define PHOTO_MAX 1024

static void com_init(void) {
    static int done = 0;
    if (!done) { CoInitializeEx(NULL, COINIT_APARTMENTTHREADED); done = 1; }
}

// Top-down BGRA (src, pitch bytes) -> bottom-up RGBA, optionally mirrored left-right.
static uint8_t* to_rgba_bottom_up(const uint8_t* src, int pitch, int w, int h, int mirror) {
    uint8_t* out = (uint8_t*)malloc((size_t)w * h * 4);
    if (!out) return NULL;
    for (int y = 0; y < h; y++) {
        const uint8_t* s = src + (size_t)y * pitch;
        uint8_t* d = out + (size_t)(h - 1 - y) * w * 4;
        for (int x = 0; x < w; x++) {
            const uint8_t* p = s + (size_t)(mirror ? w - 1 - x : x) * 4;
            d[x * 4 + 0] = p[2]; d[x * 4 + 1] = p[1]; d[x * 4 + 2] = p[0]; d[x * 4 + 3] = 255;
        }
    }
    return out;
}

// ---------------------------------------------------------------- webcam

static IMFSourceReader* open_camera(int* fw, int* fh) {
    IMFAttributes* a = NULL;
    IMFActivate** devs = NULL;
    UINT32 n = 0;
    if (FAILED(MFCreateAttributes(&a, 1))) return NULL;
    IMFAttributes_SetGUID(a, &MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE, &MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE_VIDCAP_GUID);
    HRESULT hr = MFEnumDeviceSources(a, &devs, &n);
    IMFAttributes_Release(a);
    if (FAILED(hr) || n == 0) { fprintf(stderr, "photo: no camera found\n"); if (devs) CoTaskMemFree(devs); return NULL; }
    IMFMediaSource* src = NULL;
    hr = IMFActivate_ActivateObject(devs[0], &IID_IMFMediaSource, (void**)&src);
    for (UINT32 i = 0; i < n; i++) IMFActivate_Release(devs[i]);
    CoTaskMemFree(devs);
    if (FAILED(hr)) { fprintf(stderr, "photo: camera would not start (0x%08lx)\n", (unsigned long)hr); return NULL; }
    IMFAttributes* ra = NULL;
    MFCreateAttributes(&ra, 1);
    IMFAttributes_SetUINT32(ra, &MF_SOURCE_READER_ENABLE_VIDEO_PROCESSING, TRUE);
    IMFSourceReader* rd = NULL;
    hr = MFCreateSourceReaderFromMediaSource(src, ra, &rd);
    IMFAttributes_Release(ra);
    IMFMediaSource_Release(src);
    if (FAILED(hr)) { fprintf(stderr, "photo: camera reader failed (0x%08lx)\n", (unsigned long)hr); return NULL; }
    IMFMediaType* t = NULL;
    MFCreateMediaType(&t);
    IMFMediaType_SetGUID(t, &MF_MT_MAJOR_TYPE, &MFMediaType_Video);
    IMFMediaType_SetGUID(t, &MF_MT_SUBTYPE, &MFVideoFormat_RGB32);
    hr = IMFSourceReader_SetCurrentMediaType(rd, (DWORD)MF_SOURCE_READER_FIRST_VIDEO_STREAM, NULL, t);
    IMFMediaType_Release(t);
    if (FAILED(hr)) { fprintf(stderr, "photo: camera gives no RGB32 (0x%08lx)\n", (unsigned long)hr); IMFSourceReader_Release(rd); return NULL; }
    IMFMediaType* cur = NULL;
    UINT64 size = 0;
    if (SUCCEEDED(IMFSourceReader_GetCurrentMediaType(rd, (DWORD)MF_SOURCE_READER_FIRST_VIDEO_STREAM, &cur))) {
        IMFMediaType_GetUINT64(cur, &MF_MT_FRAME_SIZE, &size);
        IMFMediaType_Release(cur);
    }
    *fw = (int)(size >> 32);
    *fh = (int)(size & 0xffffffffu);
    if (*fw <= 0 || *fh <= 0) { IMFSourceReader_Release(rd); return NULL; }
    return rd;
}

// One frame into `frame` (top-down BGRA, w*4 pitch). 1 = got one.
static int read_frame(IMFSourceReader* rd, uint8_t* frame, int w, int h) {
    DWORD stream = 0, flags = 0;
    LONGLONG ts = 0;
    IMFSample* s = NULL;
    HRESULT hr = IMFSourceReader_ReadSample(rd, (DWORD)MF_SOURCE_READER_FIRST_VIDEO_STREAM, 0, &stream, &flags, &ts, &s);
    if (FAILED(hr) || !s) return 0;
    IMFMediaBuffer* b = NULL;
    int ok = 0;
    if (SUCCEEDED(IMFSample_ConvertToContiguousBuffer(s, &b))) {
        IMF2DBuffer* b2 = NULL;
        BYTE* p = NULL;
        LONG pitch = 0;
        if (SUCCEEDED(IMFMediaBuffer_QueryInterface(b, &IID_IMF2DBuffer, (void**)&b2)) && SUCCEEDED(IMF2DBuffer_Lock2D(b2, &p, &pitch))) {
            for (int y = 0; y < h; y++) memcpy(frame + (size_t)y * w * 4, p + (ptrdiff_t)y * pitch, (size_t)w * 4);
            IMF2DBuffer_Unlock2D(b2);
            ok = 1;
        } else {
            DWORD max = 0, len = 0;
            if (SUCCEEDED(IMFMediaBuffer_Lock(b, &p, &max, &len))) {
                // RGB32 without a 2D buffer: bottom-up rows.
                if (len >= (DWORD)(w * h * 4))
                    for (int y = 0; y < h; y++) memcpy(frame + (size_t)y * w * 4, p + (size_t)(h - 1 - y) * w * 4, (size_t)w * 4);
                IMFMediaBuffer_Unlock(b);
                ok = len >= (DWORD)(w * h * 4);
            }
        }
        if (b2) IMF2DBuffer_Release(b2);
        IMFMediaBuffer_Release(b);
    }
    IMFSample_Release(s);
    return ok;
}

uint8_t* pc_photo_camera(SDL_Window* main_win, SDL_GLContext ctx, int* ow, int* oh) {
    com_init();
    if (FAILED(MFStartup(MF_VERSION, MFSTARTUP_FULL))) return NULL;
    int w = 0, h = 0;
    IMFSourceReader* rd = open_camera(&w, &h);
    uint8_t* result = NULL;
    if (rd) {
        fprintf(stderr, "photo: camera %dx%d\n", w, h);
        uint8_t* frame = (uint8_t*)calloc((size_t)w * h, 4);
        int pw = 960, ph = 960 * h / w;
        SDL_Window* pv = SDL_CreateWindow("Take your boss's photo  -  click or Space: take photo   Esc: cancel",
            SDL_WINDOWPOS_CENTERED, SDL_WINDOWPOS_CENTERED, pw, ph, SDL_WINDOW_RESIZABLE);
        // Software renderer: the game's GL context stays untouched.
        SDL_Renderer* r = pv ? SDL_CreateRenderer(pv, -1, SDL_RENDERER_SOFTWARE) : NULL;
        SDL_Texture* tx = r ? SDL_CreateTexture(r, SDL_PIXELFORMAT_ARGB8888, SDL_TEXTUREACCESS_STREAMING, w, h) : NULL;
        int done = 0, take = 0, got = 0;
        Uint32 pvid = pv ? SDL_GetWindowID(pv) : 0;
        while (tx && !done) {
            SDL_Event e;
            while (SDL_PollEvent(&e)) {
                if (e.type == SDL_QUIT) done = 1;
                if (e.type == SDL_WINDOWEVENT && e.window.windowID == pvid && e.window.event == SDL_WINDOWEVENT_CLOSE) done = 1;
                if (e.type == SDL_KEYDOWN && e.key.windowID == pvid) {
                    SDL_Keycode k = e.key.keysym.sym;
                    if (k == SDLK_ESCAPE) done = 1;
                    if (k == SDLK_SPACE || k == SDLK_RETURN) take = 1;
                }
                if (e.type == SDL_MOUSEBUTTONDOWN && e.button.windowID == pvid && e.button.button == SDL_BUTTON_LEFT) take = 1;
            }
            if (read_frame(rd, frame, w, h)) got = 1;
            if (take && got) {
                result = to_rgba_bottom_up(frame, w * 4, w, h, 1);
                *ow = w; *oh = h;
                // White flash, then close.
                SDL_SetRenderDrawColor(r, 255, 255, 255, 255);
                SDL_RenderClear(r);
                SDL_RenderPresent(r);
                SDL_Delay(120);
                break;
            }
            take = 0;
            if (got) {
                SDL_UpdateTexture(tx, NULL, frame, w * 4);
                SDL_SetRenderDrawColor(r, 0, 0, 0, 255);
                SDL_RenderClear(r);
                int ww, wh;
                SDL_GetWindowSize(pv, &ww, &wh);
                float k = (float)ww / w < (float)wh / h ? (float)ww / w : (float)wh / h;
                SDL_Rect dst = { (int)((ww - w * k) / 2), (int)((wh - h * k) / 2), (int)(w * k), (int)(h * k) };
                // Mirrored like a selfie camera (the photo is saved the same way).
                SDL_RenderCopyEx(r, tx, NULL, &dst, 0, NULL, SDL_FLIP_HORIZONTAL);
                SDL_RenderPresent(r);
            } else SDL_Delay(10);
        }
        if (tx) SDL_DestroyTexture(tx);
        if (r) SDL_DestroyRenderer(r);
        if (pv) SDL_DestroyWindow(pv);
        free(frame);
        IMFSourceReader_Release(rd);
    }
    MFShutdown();
    SDL_GL_MakeCurrent(main_win, ctx);
    SDL_RaiseWindow(main_win);
    return result;
}

// ---------------------------------------------------------------- album (file picker + WIC)

uint8_t* pc_photo_album(SDL_Window* main_win, int* ow, int* oh) {
    com_init();
    HWND owner = NULL;
    SDL_SysWMinfo info;
    SDL_VERSION(&info.version);
    if (SDL_GetWindowWMInfo(main_win, &info)) owner = info.info.win.window;
    wchar_t file[1024] = { 0 };
    OPENFILENAMEW of;
    memset(&of, 0, sizeof(of));
    of.lStructSize = sizeof(of);
    of.hwndOwner = owner;
    of.lpstrFilter = L"Pictures (*.png;*.jpg;*.jpeg;*.bmp)\0*.png;*.jpg;*.jpeg;*.bmp\0All files\0*.*\0";
    of.lpstrFile = file;
    of.nMaxFile = 1024;
    of.lpstrTitle = L"Pick your boss's photo";
    of.Flags = OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR;
    if (!GetOpenFileNameW(&of)) return NULL;
    IWICImagingFactory* f = NULL;
    if (FAILED(CoCreateInstance(&CLSID_WICImagingFactory, NULL, CLSCTX_INPROC_SERVER, &IID_IWICImagingFactory, (void**)&f))) return NULL;
    uint8_t* out = NULL;
    IWICBitmapDecoder* dec = NULL;
    IWICBitmapFrameDecode* fr = NULL;
    IWICBitmapScaler* sc = NULL;
    IWICFormatConverter* cv = NULL;
    UINT w = 0, h = 0;
    if (SUCCEEDED(IWICImagingFactory_CreateDecoderFromFilename(f, file, NULL, GENERIC_READ, WICDecodeMetadataCacheOnDemand, &dec)) &&
        SUCCEEDED(IWICBitmapDecoder_GetFrame(dec, 0, &fr)) && SUCCEEDED(IWICBitmapFrameDecode_GetSize(fr, &w, &h)) && w && h) {
        UINT nw = w, nh = h;
        if (w > PHOTO_MAX || h > PHOTO_MAX) {
            if (w >= h) { nw = PHOTO_MAX; nh = (UINT)((double)h * PHOTO_MAX / w); } else { nh = PHOTO_MAX; nw = (UINT)((double)w * PHOTO_MAX / h); }
            if (!nw) nw = 1;
            if (!nh) nh = 1;
        }
        IWICBitmapSource* srcb = (IWICBitmapSource*)fr;
        if ((nw != w || nh != h) && SUCCEEDED(IWICImagingFactory_CreateBitmapScaler(f, &sc)) &&
            SUCCEEDED(IWICBitmapScaler_Initialize(sc, srcb, nw, nh, WICBitmapInterpolationModeFant)))
            srcb = (IWICBitmapSource*)sc;
        else { nw = w; nh = h; }
        if (SUCCEEDED(IWICImagingFactory_CreateFormatConverter(f, &cv)) &&
            SUCCEEDED(IWICFormatConverter_Initialize(cv, srcb, &GUID_WICPixelFormat32bppBGRA, WICBitmapDitherTypeNone, NULL, 0.0, WICBitmapPaletteTypeCustom))) {
            uint8_t* bgra = (uint8_t*)malloc((size_t)nw * nh * 4);
            if (bgra && SUCCEEDED(IWICFormatConverter_CopyPixels(cv, NULL, nw * 4, nw * nh * 4, bgra))) {
                out = to_rgba_bottom_up(bgra, (int)nw * 4, (int)nw, (int)nh, 0);
                *ow = (int)nw; *oh = (int)nh;
            }
            free(bgra);
        }
    }
    if (cv) IWICFormatConverter_Release(cv);
    if (sc) IWICBitmapScaler_Release(sc);
    if (fr) IWICBitmapFrameDecode_Release(fr);
    if (dec) IWICBitmapDecoder_Release(dec);
    IWICImagingFactory_Release(f);
    if (!out) fprintf(stderr, "photo: could not read that picture\n");
    return out;
}
