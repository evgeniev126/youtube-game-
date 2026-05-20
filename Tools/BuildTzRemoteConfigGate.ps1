# Builds Assets/Plugins/TzRemoteConfigGate.dll from Assets/Scripts/TzRemoteConfigGate.cs
# using Bee reference set from Unity.TextMeshPro (no UnityEditor refs).
$ErrorActionPreference = 'Stop'
$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$TmpRsp = Join-Path $env:TEMP 'TzRemoteConfigGate_build.rsp'
$BaseRsp = Join-Path $ProjectRoot 'Library/Bee/artifacts/1900b0aE.dag/Unity.TextMeshPro.rsp'
$OutDll = Join-Path $ProjectRoot 'Assets/Plugins/TzRemoteConfigGate.dll'
$SrcCs = Join-Path $ProjectRoot 'Tools/TzRemoteConfigGate/TzRemoteConfigGate.cs'

if (-not (Test-Path $BaseRsp)) {
    Write-Error "Missing Bee rsp (open project in Unity once): $BaseRsp"
}
if (-not (Test-Path $SrcCs)) {
    Write-Error "Missing source: $SrcCs"
}

$editorInstance = Join-Path $ProjectRoot 'Library/EditorInstance.json'
if (-not (Test-Path $editorInstance)) {
    Write-Error "Missing Library/EditorInstance.json"
}
$ji = Get-Content $editorInstance -Raw | ConvertFrom-Json
$UnityData = $ji.app_contents_path -replace '\\', '/'
$Dotnet = Join-Path $UnityData 'NetCoreRuntime/dotnet.exe'
$Csc = Join-Path $UnityData 'DotNetSdkRoslyn/csc.dll'
if (-not (Test-Path $Dotnet)) { Write-Error "Missing dotnet: $Dotnet" }
if (-not (Test-Path $Csc)) { Write-Error "Missing csc: $Csc" }

$outRel = 'Assets/Plugins/TzRemoteConfigGate.dll'
$srcRel = 'Tools/TzRemoteConfigGate/TzRemoteConfigGate.cs'

$lines = Get-Content -LiteralPath $BaseRsp -Encoding UTF8
$out = New-Object System.Collections.Generic.List[string]

foreach ($line in $lines) {
    if ($line -match '^\s*-refout:') { continue }
    if ($line -match '^\s*-out:') {
        $out.Add('-out:"' + $outRel + '"')
        continue
    }
    if ($line -match '^\s*/additionalfile:') { continue }
    if ($line -match '^\s*-define:UNITY_EDITOR($|_)') { continue }
    if ($line -match '^\s*-r:.*DOTweenEditor\.dll') { continue }
    if ($line -match '^\s*-r:.*UnityEditor\.') { continue }
    if ($line -match '^\s*".+\.cs"\s*$') { continue }
    $out.Add($line)
}

$out.Add('"' + $srcRel + '"')

for ($i = 0; $i -lt $out.Count; $i++) {
    $s = $out[$i]
    $s = $s -replace 'Unity\.TextMeshPro\.ref\.dll', 'Unity.TextMeshPro.dll'
    $s = $s -replace 'UnityEngine\.UI\.ref\.dll', 'UnityEngine.UI.dll'
    $out[$i] = $s
}

[System.IO.File]::WriteAllLines($TmpRsp, $out, [System.Text.UTF8Encoding]::new($false))

Push-Location $ProjectRoot
try {
    & $Dotnet exec $Csc ("@" + $TmpRsp)
    if ($LASTEXITCODE -ne 0) { throw "csc exit code $LASTEXITCODE" }
}
finally {
    Pop-Location
}

if (-not (Test-Path $OutDll)) {
    Write-Error "DLL not produced: $OutDll"
}
Write-Host ('OK: ' + $OutDll)
