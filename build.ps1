$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    New-Item -ItemType Directory -Force dist | Out-Null
    & "$framework\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:dist/Valiant-Hearts-CHS.exe /win32manifest:app.manifest /reference:System.IO.Compression.dll /resource:patch-data.zip,patch-data.zip Patch.cs
    if ($LASTEXITCODE) { throw "Build failed ($LASTEXITCODE)" }
} finally { Pop-Location }
