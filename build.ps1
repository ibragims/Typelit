# Builds a Typelit release: new version -> tests -> self-contained exe -> installer (if Inno Setup is installed).
# A running Typelit from .\publish is closed before the build and started again afterwards.
#   .\build.ps1            next patch version (2.0.1 -> 2.0.2)
#   .\build.ps1 -NoBump    rebuild the same version
param([switch]$NoBump)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

# ---- version ----
$version = (Get-Content version.txt -Raw).Trim()
if (-not $NoBump) {
    $p = $version.Split('.')
    $version = "{0}.{1}.{2}" -f $p[0], $p[1], ([int]$p[2] + 1)
    Set-Content version.txt $version -NoNewline -Encoding ascii
}
Write-Host "== Typelit $version ==" -ForegroundColor Green

# ---- tests ----
dotnet run --project tests\EngineTests -- "$PSScriptRoot\Layouts"
if ($LASTEXITCODE -ne 0) { throw "Engine tests failed" }

# ---- close the running copy, otherwise its exe cannot be replaced ----
$publishDir = Join-Path $PSScriptRoot 'publish'
$running = @(Get-Process Typelit -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($publishDir, [StringComparison]::OrdinalIgnoreCase) })
foreach ($p in $running) { Write-Host "Closing running Typelit (pid $($p.Id))"; Stop-Process -Id $p.Id -Force; $p.WaitForExit(5000) | Out-Null }

try {
    dotnet publish src\Typelit -c Release -r win-x64 --self-contained true -p:Version=$version `
      -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish
    if ($LASTEXITCODE -ne 0) { throw "Publish failed" }

    # ---- code signing: only when a certificate thumbprint is set, e.g. $env:TYPELIT_SIGN_THUMBPRINT = "AB12..." ----
    $signArgs = @()
    if ($env:TYPELIT_SIGN_THUMBPRINT) {
        $signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" -ErrorAction SilentlyContinue |
          Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
        if (-not $signtool) { throw "TYPELIT_SIGN_THUMBPRINT is set, but signtool.exe was not found (install the Windows SDK)" }
        $sign = "/fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /sha1 $($env:TYPELIT_SIGN_THUMBPRINT)"
        & $signtool sign $sign.Split(' ') publish\Typelit.exe
        if ($LASTEXITCODE -ne 0) { throw "Signing Typelit.exe failed" }
        $signArgs = @("/DSIGN", "/Stypelit=`"$signtool`" sign $sign `$f")
        Write-Host "Signed with certificate $($env:TYPELIT_SIGN_THUMBPRINT)" -ForegroundColor Green
    }

    # any installed Inno Setup (6, 7, ...), newest first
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
    # start it again if it was running before
    if ($running.Count -gt 0 -and (Test-Path "$publishDir\Typelit.exe")) {
        Write-Host "Starting Typelit again"
        Start-Process "$publishDir\Typelit.exe"
    }
}
