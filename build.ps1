param([switch]$NoBump, [switch]$Store)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$version = (Get-Content version.txt -Raw).Trim()
if(-not $NoBump -and -not $Store){
    $p = $version.Split('.')
    $version = "{0}.{1}.{2}" -f $p[0], $p[1], ([int]$p[2] + 1)
    Set-Content version.txt $version -NoNewline -Encoding ascii
}
Write-Host "== Typelit $version ==" -ForegroundColor Green

dotnet run --project tests\EngineTests -- "$PSScriptRoot\Layouts"
if ($LASTEXITCODE -ne 0) { throw "Engine tests failed" }

if($Store){
	$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" -ErrorAction SilentlyContinue | Sort-Object { [version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1 -ExpandProperty FullName
	if(-not $makeappx){ throw "makeappx.exe not found: install the Windows SDK (winget install Microsoft.WindowsSDK.10.0.26100)" }
	$makepri = Join-Path (Split-Path $makeappx) 'makepri.exe'
	$packageDir = Join-Path $PSScriptRoot 'dist\store'
	$package = Join-Path $PSScriptRoot "dist\Typelit-$version.0.msix"
	if(Test-Path $packageDir){ Remove-Item $packageDir -Recurse -Force }
	New-Item $packageDir -ItemType Directory | Out-Null
	Copy-Item store\Assets $packageDir -Recurse
	$manifest = New-Object System.Xml.XmlDocument
	$manifest.Load("$PSScriptRoot\store\AppxManifest.xml")
	$manifest.Package.Identity.Version = "$version.0"
	$manifest.Save("$packageDir\AppxManifest.xml")
	& $makepri new /pr $packageDir /cf store\priconfig.xml /mn "$packageDir\AppxManifest.xml" /of "$packageDir\resources.pri" /o
	if($LASTEXITCODE -ne 0){ throw "Package resources failed" }
	dotnet publish src\Typelit -c Release -r win-x64 --self-contained true -p:Store=true -p:Version=$version -p:DebugType=none -o $packageDir
	if($LASTEXITCODE -ne 0){ throw "Store publish failed" }
	& $makeappx pack /d $packageDir /p $package /o
	if($LASTEXITCODE -ne 0){ throw "Package build failed" }
	Write-Host "Store package: dist\Typelit-$version.0.msix" -ForegroundColor Green
	return
}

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