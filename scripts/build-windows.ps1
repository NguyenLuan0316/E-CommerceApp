param([string]$Configuration = "Release")
$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$output = Join-Path $repoRoot "artifacts\windows\win-x64"
New-Item -ItemType Directory -Force -Path $output | Out-Null
dotnet restore (Join-Path $repoRoot "EcommerceAnalytics.slnx")
dotnet test (Join-Path $repoRoot "EcommerceAnalytics.slnx") -c $Configuration --no-restore
dotnet publish (Join-Path $repoRoot "src\EcommerceAnalytics.Desktop\EcommerceAnalytics.Desktop.csproj") -c $Configuration -r win-x64 --self-contained true -p:PublishTrimmed=false -o $output
Compress-Archive -Path (Join-Path $output "*") -DestinationPath (Join-Path $repoRoot "artifacts\windows\EcommerceAnalytics-win-x64.zip") -Force
Write-Host "Windows artifact: $output"
