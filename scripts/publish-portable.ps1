$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$dotnetUserDir = "$env:LocalAppData\Microsoft\dotnet"
if (Test-Path "$dotnetUserDir\dotnet.exe") {
    $env:PATH = "$dotnetUserDir;$env:PATH"
}

Write-Host "Running Optiwin unit tests..." -ForegroundColor Cyan
dotnet test "$repoRoot\Optiwin.sln" -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$running = Get-Process -Name "Optiwin" -ErrorAction SilentlyContinue
if ($running) {
    Write-Host "Closing running Optiwin instance(s)..." -ForegroundColor Yellow
    foreach ($proc in $running) {
        try {
            if ($proc.CloseMainWindow()) {
                $null = $proc.WaitForExit(2000)
            }
            if (-not $proc.HasExited) {
                Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
                $null = $proc.WaitForExit(2000)
            }
        } catch {
            # Ignore and verify below
        }
    }

    if (Get-Process -Name "Optiwin" -ErrorAction SilentlyContinue) {
        & taskkill.exe /IM Optiwin.exe /F 2>$null | Out-Null
        Start-Sleep -Milliseconds 500
    }

    if (Get-Process -Name "Optiwin" -ErrorAction SilentlyContinue) {
        throw "Optiwin.exe is still running (likely elevated via UAC while this terminal is non-elevated). Please close the Optiwin window manually or run this script from an Administrator terminal."
    }
}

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
