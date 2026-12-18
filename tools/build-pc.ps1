# Rust core -> wasm2c C -> PC test host btb\build-pc\btbpc.exe.
param([switch]$Debug)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\build-core.ps1" -Debug:$Debug
. "$PSScriptRoot\env.ps1"
$build = "$BTB\build-pc"
$sdl = ("$bt\sdl2-mingw\SDL2-2.32.10\x86_64-w64-mingw32" | Resolve-Path).Path -replace '\\', '/'
$ErrorActionPreference = 'Continue'
# Configured every time (cheap): the exe icon (btb.rc) needs the RC compiler set in an existing cache too.
# Full path: a bare name differs from the cached full path, and CMake then wipes the cache (SDL2_DIR with it).
$rc = (Get-Command llvm-windres).Source -replace '\\', '/'
cmake -S "$BTB\host\pc" -B $build -G Ninja -DCMAKE_BUILD_TYPE=Release -DCMAKE_C_COMPILER=clang "-DCMAKE_RC_COMPILER=$rc" "-DSDL2_DIR=$sdl" | Out-Null
cmake -S "$BTB\host\pc" -B $build "-DSDL2_DIR=$sdl" | Out-Null
cmake --build $build 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -match 'error|warning: implicit|FAILED|Linking' }
if ($LASTEXITCODE -ne 0) { throw "C build failed" }
Copy-Item "$sdl\bin\SDL2.dll" $build -Force
"built $build\btbpc.exe"
