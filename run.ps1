param(
    [ValidateSet('Run', 'Test', 'Publish', 'Package', 'Smoke')]
    [string]$Mode = 'Run'
)

$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Push-Location $PSScriptRoot
try {
    $dotnet = Join-Path $PSScriptRoot '.tools\dotnet\dotnet.exe'
    if (!(Test-Path $dotnet)) {
        $command = Get-Command dotnet -ErrorAction SilentlyContinue
        if (!$command) { throw 'Install the .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0.' }
        $dotnet = $command.Source
    }
    $project = 'src\SimpleDvdPlayer\SimpleDvdPlayer.csproj'
    if ($Mode -eq 'Test') {
        & $dotnet test SimpleDvdPlayer.slnx -c Release --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Tests failed. A .NET 10 SDK is required.' }
    }
    elseif ($Mode -eq 'Publish') {
        & $dotnet publish $project -c Release -r win-x64 --self-contained true -o artifacts\SimpleDvdPlayer-win-x64 --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Local packaging failed.' }
        Write-Output 'Portable build: artifacts\SimpleDvdPlayer-win-x64\SimpleDvdPlayer.exe'
    }
    elseif ($Mode -eq 'Package') {
        & $dotnet publish $project -c Release -r win-x64 --self-contained true -o artifacts\SimpleDvdPlayer-win-x64 --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Windows publish failed.' }
        $staging = Join-Path $env:TEMP "got-player-windows-package-$PID"
        try {
            New-Item -ItemType Directory -Path (Join-Path $staging 'artifacts') -Force | Out-Null
            Copy-Item 'install-windows.ps1' $staging
            Copy-Item 'artifacts\SimpleDvdPlayer-win-x64' (Join-Path $staging 'artifacts') -Recurse
            Compress-Archive -Path (Join-Path $staging '*') -DestinationPath 'artifacts\GoT-Player-Windows-x64.zip' -CompressionLevel Optimal -Force
        }
        finally { Remove-Item $staging -Recurse -Force -ErrorAction SilentlyContinue }
        Write-Output 'Windows installer bundle: artifacts\GoT-Player-Windows-x64.zip'
    }
    else {
        & $dotnet build $project -c Release --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Build failed. A .NET 10 SDK is required.' }
        $executable = Join-Path $PSScriptRoot 'src\SimpleDvdPlayer\bin\Release\net10.0-windows\SimpleDvdPlayer.exe'
        if ($Mode -eq 'Smoke') {
            $process = Start-Process $executable -ArgumentList '--smoke-test' -Wait -PassThru
            if ($process.ExitCode -ne 0) { throw 'Native UI smoke test failed. See %LOCALAPPDATA%\SimpleDvdPlayer\player.log.' }
            Write-Output 'Native UI smoke test passed.'
        }
        else { Start-Process $executable }
    }
}
finally { Pop-Location }