[CmdletBinding()]
param([string]$WavDirectory)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    & (Join-Path $PSScriptRoot 'test-startup.ps1')
    $folder=(Resolve-Path -LiteralPath 'artifacts\app').Path
    foreach($file in @('EiSky.exe','Helper\EiSkyBotao.exe','Helper\Logon.exe','NAudio.Core.dll','NAudio.Wasapi.dll','sherpa-onnx.dll','sherpa-onnx-c-api.dll','onnxruntime.dll','coreclr.dll','PresentationFramework.dll','sky.ico','pause.ico')){
        if(-not (Test-Path -LiteralPath "$folder\$file" -PathType Leaf)){throw "Missing $file"}
    }
    foreach ($line in Get-Content -LiteralPath 'scripts\models.sha256'){
        $hash,$file=$line -split '  ',2
        if((Get-FileHash -LiteralPath "$folder\model\$file").Hash -ne $hash){throw "Model mismatch: $file"}
    }
    $validation=Start-Process -FilePath "$folder\Helper\Logon.exe" -ArgumentList '--validate' -Wait -PassThru -WindowStyle Hidden
    if($validation.ExitCode -ne 0){throw "Interactive shell / task definition check failed: $($validation.ExitCode)"}
    if((-not $WavDirectory)){
        $WavDirectory=Join-Path $root 'artifacts\silent-test'
        New-Item -Path $WavDirectory -ItemType Directory -Force|Out-Null
        $wavPath=Join-Path $WavDirectory 'silent.wav'
        $out=[IO.BinaryWriter]::new([IO.File]::Create($wavPath))
        try {
            $out.Write([Text.Encoding]::ASCII.GetBytes('RIFF')); $out.Write([int]32036)
            $out.Write([Text.Encoding]::ASCII.GetBytes('WAVEfmt ')); $out.Write([int]16)
            $out.Write([int16]1); $out.Write([int16]1); $out.Write([int]16000)
            $out.Write([int]32000); $out.Write([int16]2); $out.Write([int16]16)
            $out.Write([Text.Encoding]::ASCII.GetBytes('data')); $out.Write([int]32000)
            $out.Write([byte[]]::new(32000))
        } finally {$out.Dispose()}
    }
    $samples=(Resolve-Path -LiteralPath $WavDirectory).Path
    $output=Join-Path $root 'artifacts\test-results.txt'
    $argsForTest='--test "{0}" "{1}" 2.0 0.25 2' -f $samples,$output
    $process=Start-Process -FilePath "$folder\EiSky.exe" -WindowStyle Hidden -ArgumentList $argsForTest -PassThru -Wait
    if($process.ExitCode -ne 0){throw "Detector exited with code $($process.ExitCode)"}
    $lines=@(Get-Content -LiteralPath $output)
    if(!$lines.Count -or $lines -match '^silent\.wav\|.+'){throw 'Empty fixture set or activation during silence.'}
    if($lines -match '^positive-.*\.wav\|$' -or $lines -match '^negative-.*\.wav\|.+'){throw 'Unexpected keyword result.'}
    if((Get-FileHash 'artifacts\EiSky-Setup-x64.exe').Hash -ne ((Get-Content 'artifacts\SHA256SUMS.txt') -split ' ')[0]){throw 'Installer mismatch.'}
    Write-Output "Verified payload, task definition, installer and $($lines.Count) audio files. No device or task was changed."
} finally {Pop-Location}
