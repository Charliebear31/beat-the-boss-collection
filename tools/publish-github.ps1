# Push the source to GitHub and upload the Desktop exe, zipped, as a new release.
# Usage: .\tools\publish-github.ps1 -Version 0.1 [-Notes "what changed"]
# Run after tools\install-pc.ps1 so the Desktop exe is the newest build.
param([Parameter(Mandatory)][string]$Version, [string]$Notes = '')
$ErrorActionPreference = 'Stop'
$BTBDIR = (Resolve-Path "$PSScriptRoot\..").Path
$GIT = 'C:\Users\ilove\pvz-wiiu-port\buildtools\mingit\cmd\git.exe'
$GH = 'C:\Program Files\GitHub CLI\gh.exe'
$REPO = 'Charliebear31/beat-the-boss-collection'
$EXE = 'C:\Users\ilove\Desktop\Beat the Boss Collection (PC)\Beat the Boss Collection.exe'
$ZIPDIR = "$BTBDIR\out\release"
$ZIP = "$ZIPDIR\Beat the Boss Collection.zip"
if (-not (Test-Path $EXE)) { throw "no exe at $EXE" }

# Source: commit anything changed and push (MinGit + gh login; msys git cannot push).
$ErrorActionPreference = 'Continue'
& $GIT -C $BTBDIR add -A 2>$null
& $GIT -C $BTBDIR commit -q -m "v$Version" -m "Co-authored-by: Claude <noreply@anthropic.com>" 2>$null
& $GIT -C $BTBDIR -c "credential.helper=" -c "credential.helper=!'C:/Program Files/GitHub CLI/gh.exe' auth git-credential" push origin main 2>&1 | ForEach-Object { "$_" }
$ErrorActionPreference = 'Stop'

# Release: the exe alone in a zip.
New-Item -ItemType Directory -Force $ZIPDIR | Out-Null
if (Test-Path -LiteralPath $ZIP) { Remove-Item -LiteralPath $ZIP }
Compress-Archive -LiteralPath $EXE -DestinationPath $ZIP -CompressionLevel Optimal
if (-not $Notes) { $Notes = "Beat the Boss Collection v$Version. Unzip and run Beat the Boss Collection.exe. BTB1 and BTB2 are playable; BTB3 and BTB4 are still in the works." }
& $GH release create "v$Version" $ZIP -R $REPO --title "Beat the Boss Collection v$Version" --notes $Notes
"released v$Version"
