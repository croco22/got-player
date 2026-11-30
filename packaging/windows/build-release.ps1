param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$')]
    [string]$Repository,
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+$')]
    [string]$Version,
    [Parameter(Mandatory = $true)]
    [string]$InnoCompiler
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$artifacts = Join-Path $root 'artifacts'
$staging = Join-Path ([System.IO.Path]::GetTempPath()) ("got-player-release-" + [guid]::NewGuid())
$payload = Join-Path $artifacts 'GoT-Player-Windows-x64-payload.zip'
$dotnet = Join-Path $root '.tools\dotnet\dotnet.exe'
if (!(Test-Path $dotnet)) { $dotnet = (Get-Command dotnet -ErrorAction Stop).Source }

try {
    New-Item -ItemType Directory -Path $staging, $artifacts -Force | Out-Null
    & $dotnet publish (Join-Path $root 'src\SimpleDvdPlayer\SimpleDvdPlayer.csproj') -c Release -r win-x64 --self-contained true -o $staging --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Windows publish failed.' }
    Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $payload -CompressionLevel Optimal -Force
    $hash = (Get-FileHash $payload -Algorithm SHA256).Hash
    $size = (Get-ChildItem $staging -File -Recurse | Measure-Object Length -Sum).Sum
    $url = "https://github.com/$Repository/releases/download/v$Version/GoT-Player-Windows-x64-payload.zip"
    & $InnoCompiler "/DAppVersion=$Version" "/DPayloadUrl=$url" "/DPayloadHash=$hash" "/DPayloadSize=$size" (Join-Path $PSScriptRoot 'setup.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Windows installer compilation failed.' }
    & $InnoCompiler "/DAppVersion=$Version" "/DOfflinePayloadDir=$staging" (Join-Path $PSScriptRoot 'setup.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Windows offline installer compilation failed.' }
}
finally {
    Remove-Item $staging -Recurse -Force -ErrorAction SilentlyContinue
}