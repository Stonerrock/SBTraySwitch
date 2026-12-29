param(
    [string]$Version = "1.0.0",
    [string]$Tag = "",
    [string]$OutputDir = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$cleanVersion = $Version.Trim().TrimStart("v", "V")
if ($cleanVersion -notmatch '^\d+\.\d+\.\d+$') {
    throw "Invalid semantic version '$Version'. Expected format: X.Y.Z or vX.Y.Z"
}

if ([string]::IsNullOrWhiteSpace($Tag)) {
    $Tag = "v$cleanVersion"
}

if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path $repoRoot "artifacts\release"
}

$assemblyVersion = "$cleanVersion.0"
$solutionPath = Join-Path $repoRoot "SBTraySwitch.sln"
$buildOutputDir = Join-Path $repoRoot "src\SBTraySwitch\bin\x86\Release\net48"

Write-Host "Building SBTraySwitch $Tag (Version=$cleanVersion, AssemblyVersion=$assemblyVersion)..."
dotnet build $solutionPath -c Release -p:Platform=x86 "-p:Version=$cleanVersion" "-p:AssemblyVersion=$assemblyVersion" "-p:FileVersion=$assemblyVersion" --nologo /warnaserror
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE."
}

$exePath = Join-Path $buildOutputDir "SBTraySwitch.exe"
$exeConfigPath = Join-Path $buildOutputDir "SBTraySwitch.exe.config"
$duplicateAppConfig = Join-Path $buildOutputDir "App.config"

if (-not (Test-Path -LiteralPath $exePath)) {
    throw "Missing build output: $exePath"
}
if (-not (Test-Path -LiteralPath $exeConfigPath)) {
    throw "Missing build output: $exeConfigPath"
}
if (Test-Path -LiteralPath $duplicateAppConfig) {
    throw "Unexpected duplicate App.config found in build output: $duplicateAppConfig"
}

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

$zipName = "SBTraySwitch-$Tag-win-x86.zip"
$zipOutPath = Join-Path $OutputDir $zipName
$exeOutPath = Join-Path $OutputDir "SBTraySwitch.exe"
$sumsOutPath = Join-Path $OutputDir "SHA256SUMS.txt"

$stagingDir = Join-Path ([System.IO.Path]::GetTempPath()) ("SBTraySwitch-pkg-" + [System.Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force -Path $stagingDir | Out-Null

try {
    Copy-Item -LiteralPath $exePath -Destination (Join-Path $stagingDir "SBTraySwitch.exe") -Force
    Copy-Item -LiteralPath $exeConfigPath -Destination (Join-Path $stagingDir "SBTraySwitch.exe.config") -Force
    Copy-Item -LiteralPath (Join-Path $repoRoot "LICENSE") -Destination (Join-Path $stagingDir "LICENSE") -Force
    Copy-Item -LiteralPath (Join-Path $repoRoot "README.md") -Destination (Join-Path $stagingDir "README.md") -Force

    if (Test-Path -LiteralPath $zipOutPath) {
        Remove-Item -LiteralPath $zipOutPath -Force
    }

    Compress-Archive -Path (Join-Path $stagingDir "*") -DestinationPath $zipOutPath -CompressionLevel Optimal -Force
    Copy-Item -LiteralPath $exePath -Destination $exeOutPath -Force
}
finally {
    if (Test-Path -LiteralPath $stagingDir) {
        Remove-Item -LiteralPath $stagingDir -Recurse -Force
    }
}

$zipHash = (Get-FileHash -LiteralPath $zipOutPath -Algorithm SHA256).Hash.ToLowerInvariant()
$exeHash = (Get-FileHash -LiteralPath $exeOutPath -Algorithm SHA256).Hash.ToLowerInvariant()

$sumsContent = "$zipHash  $zipName`n$exeHash  SBTraySwitch.exe`n"
[System.IO.File]::WriteAllText($sumsOutPath, $sumsContent, [System.Text.UTF8Encoding]::new($false))

Write-Host ""
Write-Host "Release package created in: $OutputDir"
Get-ChildItem -LiteralPath $OutputDir | Select-Object Name, Length | Format-Table -AutoSize
Write-Host "SHA256SUMS.txt:"
Write-Host $sumsContent
