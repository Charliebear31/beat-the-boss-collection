# PC test host (llvm-mingw x64 + SDL2 + OpenGL 3.3). Built by tools/build-pc.ps1.
cmake_minimum_required(VERSION 3.20)
project(btbpc C RC)

set(HOST ${CMAKE_CURRENT_LIST_DIR}/..)
set(GEN ${HOST}/../gen)
file(GLOB GEN_SOURCES ${GEN}/btb_*.c)
# -O2 (was -O1, which overrode the target's -O2 for all game code: BTB1 ran ~28 fps, 2026-12-16).
set_source_files_properties(${GEN_SOURCES} PROPERTIES COMPILE_OPTIONS "-O2;-w")

add_executable(btbpc
    ${GEN_SOURCES}
    ${HOST}/wasm-rt/wasm-rt-impl.c
    ${HOST}/wasm-rt/wasm-rt-mem-impl.c
    ${HOST}/wasm-rt/wasm-rt-exceptions-impl.c
    ${HOST}/jg_core.c
    gfx_gl.c
    photo_win.c
    main_pc.c
    btb.rc)
target_include_directories(btbpc PRIVATE ${HOST} ${HOST}/pc ${HOST}/wasm-rt ${GEN} ${SDL2_DIR}/include ${SDL2_DIR}/include/SDL2)
# wasm2c counts calls and traps at WASM_RT_MAX_CALL_STACK_DEPTH (default 500): BTB1's thumbtack hit on the boss
# goes deeper than that (fine natively), so the limit is raised and the main thread gets a big stack reserve.
target_compile_definitions(btbpc PRIVATE WASM_RT_USE_MMAP=0 WASM_RT_MEMCHECK_BOUNDS_CHECK=1 SDL_MAIN_HANDLED WASM_RT_MAX_CALL_STACK_DEPTH=20000)
# GUI program (no console window); logs go to out\collection-log.txt (main_pc.c) or a redirect.
target_link_options(btbpc PRIVATE -Wl,--stack,268435456 -Wl,--subsystem,windows)
target_compile_options(btbpc PRIVATE -O2)
# Media Foundation (webcam), WIC + comdlg32 (album picker): BTB2 custom boss photo (photo_win.c).
# SDL2 linked statically (single-file build: no SDL2.dll beside the exe); the rest are SDL2's own Windows libs.
target_link_libraries(btbpc PRIVATE ${SDL2_DIR}/lib/libSDL2.a opengl32 mfplat mf mfreadwrite mfuuid ole32 windowscodecs comdlg32 uuid
    m dinput8 dxguid user32 gdi32 winmm imm32 oleaut32 shell32 setupapi version)
