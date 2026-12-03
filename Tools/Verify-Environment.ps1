param([string]$EditorPath)
. (Join-Path $PSScriptRoot 'Unity.Common.ps1')
$editor = Find-UnityEditor $EditorPath
$editorDir = Split-Path $editor
$win = Join-Path $editorDir 'Data\PlaybackEngines\windowsstandalonesupport'
if (-not (Test-Path -LiteralPath $win -PathType Container)) {
    throw "Windows Standalone support was not found beside $editor."
}
$sdk = Get-Command dotnet.exe -ErrorAction SilentlyContinue
if ($sdk) { $sdkPath = $sdk.Source } else { $sdkPath = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe' }
if (-not (Test-Path -LiteralPath $sdkPath -PathType Leaf)) { throw '.NET SDK was not found.' }
$sdkVersions = & $sdkPath --list-sdks
if (-not $sdkVersions) { throw '.NET reports that no SDKs are installed.' }
$runtimes = & $sdkPath --list-runtimes
$gitVersion = & git --version
if ($LASTEXITCODE -ne 0) { throw 'Git was not found.' }
$lfsVersion = & git lfs version
if ($LASTEXITCODE -ne 0) { throw 'Git LFS was not found.' }
[pscustomobject]@{ Project = $script:ProjectRoot; Editor = $editor; EditorVersion = $script:RequiredVersion
    WindowsSupport = $win; DotNet = $sdkPath; SDKs = $sdkVersions; Runtimes = $runtimes
    Git = $gitVersion; GitLfs = $lfsVersion }
