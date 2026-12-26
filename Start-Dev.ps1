# Runs TestApi, the server the live tests call, on https://localhost:5201. No Docker needed.
# It runs from its own folder (src\TestApi\bin\dev), so it does not lock the files of a normal build.
#
#   .\Start-Dev.ps1          build and (re)start -- run this after changing TestApi
#   .\Start-Dev.ps1 stop     stop it
#   .\Start-Dev.ps1 logs     follow the log

[CmdletBinding()]
param(
    [ValidateSet('up', 'stop', 'logs')]
    [string]$Command = 'up'
)

$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'src\TestApi\TestApi.csproj'
$folder = Join-Path $PSScriptRoot 'src\TestApi\bin\dev'
$exe = Join-Path $folder 'Fuzn.FluentHttp.TestApi.exe'
$log = Join-Path $PSScriptRoot 'src\TestApi\bin\dev.log'
$url = 'https://localhost:5201'

function Stop-TestApi {
    $running = Get-Process -Name 'Fuzn.FluentHttp.TestApi' -ErrorAction Ignore | Where-Object Path -eq $exe
    if ($running) {
        $running | Stop-Process -Force
        $running | Wait-Process -Timeout 10
    }
}

switch ($Command) {
    'stop' {
        Stop-TestApi
        Write-Host 'Stopped.'
    }
    'logs' {
        Get-Content $log -Tail 50 -Wait
    }
    'up' {
        dotnet dev-certs https --check --trust | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'The HTTPS development certificate is not trusted. Run: dotnet dev-certs https --trust' }

        Stop-TestApi

        $other = Get-NetTCPConnection -LocalPort 5201 -State Listen -ErrorAction Ignore | Select-Object -First 1
        if ($other) {
            $name = (Get-Process -Id $other.OwningProcess).ProcessName
            throw "Port 5201 is used by $name (process $($other.OwningProcess)). Stop it and try again."
        }

        dotnet publish $project --configuration Release --output $folder --verbosity quiet --nologo
        if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed (exit $LASTEXITCODE)" }

        # cmd writes the log, so that TestApi does not hold on to the output of the calling terminal.
        $run = "`"`"$exe`" --urls $url --environment Development > `"$log`" 2>&1`""
        Start-Process cmd -ArgumentList '/c', $run -WorkingDirectory $folder -WindowStyle Hidden

        foreach ($attempt in 1..40) {
            try {
                Invoke-WebRequest -Uri $url -TimeoutSec 2 | Out-Null
                Write-Host "TestApi is running on $url" -ForegroundColor Green
                Write-Host 'Run the tests: cd src; dotnet test      Stop: .\Start-Dev.ps1 stop'
                return
            }
            catch {
                Start-Sleep -Milliseconds 500
            }
        }
        throw "TestApi did not answer on $url. See: .\Start-Dev.ps1 logs"
    }
}
