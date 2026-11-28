param(
    [switch]$FrameworkDependent,
    [string]$Output = "dist\win-x64"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root "src\RdpBotManager\RdpBotManager.csproj"
$outDir = Join-Path $root $Output

if (Test-Path $outDir) { Remove-Item -Recurse -Force $outDir }
New-Item -ItemType Directory -Force $outDir | Out-Null

$publishArgs = @(
    "publish", $project,
    "-c", "Release",
    "-r", "win-x64",
    "-o", $outDir,
    "-p:PublishSingleFile=true",
    "-p:EnableCompressionInSingleFile=true",
    "-p:IncludeNativeLibrariesForSelfExtract=true",
    "-p:DebugType=embedded"
)

if ($FrameworkDependent) {
    $publishArgs += "-p:SelfContained=false"
    Write-Host "Framework-dependent build (requires .NET 8 Desktop Runtime)..." -ForegroundColor Cyan
} else {
    $publishArgs += "-p:SelfContained=true"
    Write-Host "Self-contained portable build..." -ForegroundColor Cyan
}

& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

$exe = Join-Path $outDir "RdpBotManager.exe"
if (-not (Test-Path $exe)) { throw "Not found: $exe" }

Copy-Item (Join-Path $root "README.md") $outDir -ErrorAction SilentlyContinue
Copy-Item (Join-Path $root "LICENSE") $outDir -ErrorAction SilentlyContinue
Copy-Item (Join-Path $root "NOTICE") $outDir -ErrorAction SilentlyContinue
$docsDir = Join-Path $outDir "docs"
New-Item -ItemType Directory -Force $docsDir | Out-Null
Copy-Item (Join-Path $root "docs\screenshot.png") $docsDir -ErrorAction SilentlyContinue

$size = [math]::Round((Get-Item $exe).Length / 1MB, 1)
Write-Host ""
Write-Host "Built: $exe ($size MB)" -ForegroundColor Green
Write-Host "Folder: $outDir" -ForegroundColor Green
