param([string]$Destination)
. (Join-Path $PSScriptRoot 'Unity.Common.ps1')
if (-not $Destination) { $Destination = Join-Path $script:ProjectRoot ('Logs\Collected\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff')) }
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
$automation = Join-Path $script:ProjectRoot 'Logs\Automation'
if (Test-Path -LiteralPath $automation) {
    Get-ChildItem -LiteralPath $automation -File | Copy-Item -Destination $Destination
}
foreach ($name in 'Editor.log', 'Editor-prev.log', 'upm.log') {
    $path = Join-Path $env:LOCALAPPDATA "Unity\Editor\$name"
    if (Test-Path -LiteralPath $path) { Copy-Item -LiteralPath $path -Destination $Destination }
}
Get-ChildItem -LiteralPath $Destination -File | Select-Object Name, Length, FullName
