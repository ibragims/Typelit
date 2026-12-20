param([Parameter(Mandatory)][string]$File)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$metadata = Join-Path $root 'signing.json'

$signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\signtool.exe" -ErrorAction SilentlyContinue |
  Sort-Object { [version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1 -ExpandProperty FullName
if (-not $signtool) { throw "signtool.exe not found: install the Windows SDK (winget install Microsoft.WindowsSDK.10.0.26100)" }

if (Test-Path $metadata) {
    $dlib = $env:TYPELIT_SIGN_DLIB
    if (-not $dlib) {
        $dlib = Get-ChildItem "$env:LOCALAPPDATA\Microsoft", "$env:ProgramFiles\Microsoft", "${env:ProgramFiles(x86)}\Microsoft" -Recurse -Filter Azure.CodeSigning.Dlib.dll -ErrorAction SilentlyContinue |
          Where-Object { $_.Directory.Name -eq 'x64' } | Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $dlib -or -not (Test-Path $dlib)) {
        throw "Azure.CodeSigning.Dlib.dll not found: winget install -e --id Microsoft.Azure.ArtifactSigningClientTools (or set TYPELIT_SIGN_DLIB to its x64 path)"
    }
    & $signtool sign /v /fd SHA256 /tr http://timestamp.acs.microsoft.com /td SHA256 /dlib $dlib /dmdf $metadata $File
}
elseif ($env:TYPELIT_SIGN_THUMBPRINT) {
    & $signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /sha1 $env:TYPELIT_SIGN_THUMBPRINT $File
}
else { throw "No signing set up: create signing.json or set TYPELIT_SIGN_THUMBPRINT" }
if ($LASTEXITCODE -ne 0) { throw "Signing failed: $File" }
