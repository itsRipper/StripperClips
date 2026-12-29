param(
    [string]$SptRoot = $env:SPT_ROOT,
    # Fika.Core.dll 3.0. The co-op layer is skipped when it is not found.
    [string]$FikaCore = $(if ($SptRoot) { Join-Path $SptRoot 'BepInEx\plugins\Fika\Fika.Core.dll' })
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if ($FikaCore -and !(Test-Path -LiteralPath $FikaCore)) {
    if ($PSBoundParameters.ContainsKey('FikaCore')) { throw "Fika.Core.dll not found at $FikaCore." }
    $FikaCore = ''
}
if ($FikaCore) {
    $FikaCore = [IO.Path]::GetFullPath($FikaCore)
    $fikaVersion = [Reflection.AssemblyName]::GetAssemblyName($FikaCore).Version
    if ($fikaVersion.Major -ne 3 -or $fikaVersion.Minor -ne 0) { throw "The co-op layer needs Fika 3.0, but $FikaCore is $fikaVersion." }
}

foreach ($bundle in Get-ChildItem "$root\clips", "$root\items" -Filter '*.bundle') {
    $bytes = [IO.File]::ReadAllBytes($bundle.FullName)
    if ([Text.Encoding]::ASCII.GetString($bytes, 0, 7) -ne 'UnityFS') { throw "$($bundle.Name) is a Git LFS pointer. Run git lfs pull." }
}

function Invoke-Step([string]$name, [scriptblock]$command) {
    Write-Host "== $name"
    & $command
    if ($LASTEXITCODE -ne 0) { throw "$name failed (exit code $LASTEXITCODE)." }
}

Invoke-Step 'tests' { dotnet run --project "$root\tests\StripperClips.Tests" -c Release }
Invoke-Step 'client' { dotnet build "$root\client" -c Release -p:ContinuousIntegrationBuild=true -nologo }
Invoke-Step 'server' { dotnet build "$root\server" -c Release -p:ContinuousIntegrationBuild=true -nologo }
if ($FikaCore) {
    Invoke-Step 'fika' { dotnet build "$root\fika" -c Release "-p:FikaCore=$FikaCore" -p:ContinuousIntegrationBuild=true -nologo }
    Invoke-Step 'fika-tests' { dotnet run --project "$root\tests\StripperClips.Fika.Tests" -c Release "-p:FikaCore=$FikaCore" }
} else {
    Write-Host '== fika skipped: Fika.Core.dll not found. Pass -FikaCore to build the co-op layer.'
}
