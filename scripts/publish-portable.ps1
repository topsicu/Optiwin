$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$dotnetUserDir = "$env:LocalAppData\Microsoft\dotnet"
if (Test-Path "$dotnetUserDir\dotnet.exe") {
    $env:PATH = "$dotnetUserDir;$env:PATH"
}

Write-Host "Running Optiwin unit tests..." -ForegroundColor Cyan
dotnet test "$repoRoot\Optiwin.sln" -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Publishing portable single-file Optiwin.exe..." -ForegroundColor Cyan
$distDir = "$repoRoot\dist"
if (Test-Path $distDir) {
    Remove-Item "$distDir\*" -Force -Recurse -ErrorAction SilentlyContinue
}

dotnet publish "$repoRoot\src\Optiwin.App\Optiwin.App.csproj" `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o $distDir

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$exePath = "$distDir\Optiwin.exe"
if (-not (Test-Path $exePath)) {
    throw "Expected portable executable was not produced at $exePath"
}

$info = Get-Item $exePath
$hash = (Get-FileHash $exePath -Algorithm SHA256).Hash
$sizeMb = [math]::Round($info.Length / 1MB, 2)

Write-Host ""
Write-Host "Portable build succeeded!" -ForegroundColor Green
Write-Host "  Output : $exePath"
Write-Host "  Size   : $sizeMb MB"
Write-Host "  SHA256 : $hash"
