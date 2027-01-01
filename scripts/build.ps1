# Run in a normal PowerShell 7 session on Windows 11 x64.
[CmdletBinding()]
param([string]$Iscc = (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'))
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root=Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    if(-not [Environment]::Is64BitProcess){throw 'Run PowerShell x64.'}
    if(-not (Test-Path -LiteralPath $Iscc -PathType Leaf)){throw 'Specify the path to ISCC.exe with -Iscc.'}
    if(Test-Path -LiteralPath 'artifacts\app'){throw 'Use a fresh checkout or move artifacts\app before rebuilding.'}
    foreach ($line in Get-Content -LiteralPath 'scripts\models.sha256'){
        $hash,$file=$line -split '  ',2
        if((Get-FileHash -LiteralPath "src\EiSky\model\$file" -Algorithm SHA256).Hash -ne $hash){throw "Model mismatch: $file"}
    }
    dotnet restore src\EiSky\EiSky.csproj --locked-mode --source https://api.nuget.org/v3/index.json
    if($LASTEXITCODE -ne 0){throw 'NuGet restore failed'}
    dotnet publish src\EiSky\EiSky.csproj -c Release --no-restore -o artifacts\app
    if($LASTEXITCODE -ne 0){throw 'Detector compilation failed'}
    $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    New-Item -ItemType Directory -Force -Path 'artifacts\app\Helper'|Out-Null
    & "$fx\csc.exe" /nologo /t:winexe /platform:x64 /optimize+ /codepage:65001 /win32icon:src\EiSky\sky.ico /out:artifacts\app\Helper\EiSkyBotao.exe "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\UIAutomationTypes.dll" "/r:$fx\WPF\UIAutomationClient.dll" src\Helper\EiSkyBotao.cs
    if($LASTEXITCODE -ne 0){throw 'Helper compilation failed'}
    & "$fx\csc.exe" /nologo /t:winexe /platform:x64 /optimize+ /codepage:65001 /win32icon:src\EiSky\sky.ico /out:artifacts\app\Helper\Logon.exe /r:Microsoft.CSharp.dll installer\Logon.cs
    if($LASTEXITCODE -ne 0){throw 'Logon compilation failed'}
    & $Iscc /Q 'installer\EiSky.iss'
    if($LASTEXITCODE -ne 0){throw 'Inno Setup failed'}
    $name='EiSky-Setup-x64.exe'
    $hash=(Get-FileHash -LiteralPath "artifacts\$name" -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $name" | Set-Content -LiteralPath 'artifacts\SHA256SUMS.txt' -Encoding ascii
    Write-Output "Installer: $root\artifacts\$name"
} finally {Pop-Location}
