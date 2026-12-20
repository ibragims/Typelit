param([switch]$NoBump)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$version = (Get-Content version.txt -Raw).Trim()
if (-not $NoBump) {
    $p = $version.Split('.')
    $version = "{0}.{1}.{2}" -f $p[0], $p[1], ([int]$p[2] + 1)
    Set-Content version.txt $version -NoNewline -Encoding ascii
}
Write-Host "== Typelit $version ==" -ForegroundColor Green

dotnet run --project tests\EngineTests -- "$PSScriptRoot\Layouts"
if ($LASTEXITCODE -ne 0) { throw "Engine tests failed" }

$publishDir = Join-Path $PSScriptRoot 'publish'
$running = @(Get-Process Typelit -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($publishDir, [StringComparison]::OrdinalIgnoreCase) })
foreach ($p in $running) { Write-Host "Closing running Typelit (pid $($p.Id))"; Stop-Process -Id $p.Id -Force; $p.WaitForExit(5000) | Out-Null }

try {
    dotnet publish src\Typelit -c Release -r win-x64 --self-contained false -p:Version=$version `
      -p:PublishSingleFile=true -p:DebugType=none -o publish
    if ($LASTEXITCODE -ne 0) { throw "Publish failed" }

    $signArgs = @()
    if ((Test-Path "$PSScriptRoot\signing.json") -or $env:TYPELIT_SIGN_THUMBPRINT) {
        $signScript = "$PSScriptRoot\installer\sign.ps1"
        & powershell -NoProfile -ExecutionPolicy Bypass -File $signScript publish\Typelit.exe
        if ($LASTEXITCODE -ne 0) { throw "Signing Typelit.exe failed" }
        $signArgs = @("/DSIGN", "/Stypelit=powershell.exe -NoProfile -ExecutionPolicy Bypass -File `$q$signScript`$q `$f")
        Write-Host "Typelit.exe signed" -ForegroundColor Green
    }
    else { Write-Host "Not signed (no signing.json): Windows SmartScreen will warn about an unknown publisher" -ForegroundColor Yellow }

    $iscc = Get-ChildItem "$env:ProgramFiles\Inno Setup*\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup*\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup*\ISCC.exe" -ErrorAction SilentlyContinue |
      Sort-Object { $_.VersionInfo.FileVersionRaw } -Descending | Select-Object -First 1 -ExpandProperty FullName
    if ($iscc) {
        Write-Host "Inno Setup: $iscc"
        & $iscc "/DAppVersion=$version" @signArgs installer\Typelit.iss
        if ($LASTEXITCODE -ne 0) { throw "Installer build failed" }
        Write-Host "Installer: dist\TypelitSetup-$version.exe" -ForegroundColor Green
    }
    else { Write-Warning "Inno Setup not found: installer not built." }
    Write-Host "App: publish\Typelit.exe ($version)" -ForegroundColor Green
}
finally {
    if ($running.Count -gt 0 -and (Test-Path "$publishDir\Typelit.exe")) {
        Write-Host "Starting Typelit again"
        Start-Process "$publishDir\Typelit.exe"
    }
}
