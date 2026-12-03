Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$script:ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$script:RequiredVersion = ([regex]::Match((Get-Content (Join-Path $script:ProjectRoot 'ProjectSettings\ProjectVersion.txt') -Raw), '(?m)^m_EditorVersion:\s*(\S+)')).Groups[1].Value

function Find-UnityEditor {
    param([string]$EditorPath)
    if (-not $script:RequiredVersion) { throw 'ProjectVersion.txt does not declare an editor version.' }
    $candidates = @($EditorPath, $env:UNITY_EDITOR_PATH)
    $hubSettings = @(
        (Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'),
        (Join-Path $env:APPDATA 'UnityHub\settings.json')
    )
    foreach ($settings in $hubSettings) {
        if (-not (Test-Path -LiteralPath $settings)) { continue }
        try { $data = Get-Content -LiteralPath $settings -Raw | ConvertFrom-Json } catch { continue }
        $roots = @($data)
        foreach ($propertyName in 'path', 'installPath', 'secondaryInstallPath', 'editorInstallPath') {
            $property = $data.PSObject.Properties[$propertyName]
            if ($property) { $roots += $property.Value }
        }
        foreach ($root in $roots) {
            if ($root -is [string] -and [IO.Path]::IsPathRooted($root)) {
                $candidates += Join-Path $root "$script:RequiredVersion\Editor\Unity.exe"
            }
        }
    }
    $candidates += Join-Path $env:ProgramFiles "Unity\Hub\Editor\$script:RequiredVersion\Editor\Unity.exe"
    $command = Get-Command Unity.exe -ErrorAction SilentlyContinue
    if ($command) { $candidates += $command.Source }
    foreach ($candidate in ($candidates | Where-Object { $_ } | Select-Object -Unique)) {
        if (-not (Test-Path -LiteralPath $candidate -PathType Leaf)) { continue }
        $item = Get-Item -LiteralPath $candidate
        if ($item.VersionInfo.ProductVersion -like "$script:RequiredVersion*" -or
            $item.Directory.Parent.Name -eq $script:RequiredVersion) {
            return $item.FullName
        }
    }
    throw "Unity $script:RequiredVersion was not found. Pass -EditorPath or set UNITY_EDITOR_PATH."
}

function New-UnityLogPath {
    param([string]$Label, [string]$Extension = 'log')
    $directory = Join-Path $script:ProjectRoot 'Logs\Automation'
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
    return Join-Path $directory "$stamp-$Label.$Extension"
}

function Start-UnityProcess {
    param([string]$Editor, [string[]]$Arguments, [switch]$Batch)
    $parts = foreach ($argument in $Arguments) {
        if ($argument -match '["\r\n]') { throw 'Unity arguments cannot contain quotes or line breaks.' }
        '"' + ($argument -replace '(\\+)$', '$1$1') + '"'
    }
    $parameters = @{
        FilePath = $Editor
        WorkingDirectory = $script:ProjectRoot
        ArgumentList = $parts -join ' '
        PassThru = $true
    }
    if ($Batch) {
        $parameters.Wait = $true
        $parameters.WindowStyle = 'Hidden'
    }
    Start-Process @parameters
}

function Assert-UnityLog {
    param([string]$Log, [int]$ExitCode)
    if (-not (Test-Path -LiteralPath $Log -PathType Leaf)) { throw "Unity produced no log (exit $ExitCode): $Log" }
    $errors = Select-String -LiteralPath $Log -Pattern 'error CS\d+|Scripts have compiler errors|aborting batchmode|Failed to resolve packages|Missing or invalid license|No valid Unity Editor license|Compilation failed' -CaseSensitive:$false
    if ($ExitCode -ne 0 -or $errors) {
        $details = ($errors | Select-Object -First 15 | ForEach-Object Line) -join [Environment]::NewLine
        throw "Unity failed (exit $ExitCode). Log: $Log`n$details"
    }
}
