[CmdletBinding()]
param(
    [string]$Runtime = "win-x64",
    [string]$Configuration = "Release",
    [string]$Version = ""
)

$ErrorActionPreference = "Stop"
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$outputRoot = Join-Path $repositoryRoot "artifacts"
$artifactName = if ($Configuration -eq "Debug") { "$Runtime-debug" } else { $Runtime }
$publishDirectory = Join-Path $outputRoot $artifactName
$archivePath = Join-Path $outputRoot "GameTimeRecord-$artifactName.zip"
$project = Join-Path $repositoryRoot "src/GameTimeRecord.App/GameTimeRecord.App.csproj"

if (Test-Path $publishDirectory) {
    Remove-Item $publishDirectory -Recurse -Force
}

New-Item $publishDirectory -ItemType Directory -Force | Out-Null

$publishArguments = @(
    "publish",
    $project,
    "--configuration", $Configuration,
    "--runtime", $Runtime,
    "--self-contained", "true",
    "--output", $publishDirectory,
    "-p:PublishSingleFile=true",
    "-p:IncludeNativeLibrariesForSelfExtract=true"
)

if ($Configuration -ne "Debug") {
    $publishArguments += @(
        "-p:DebugType=None",
        "-p:DebugSymbols=false"
    )
}

if (-not [string]::IsNullOrWhiteSpace($Version)) {
    $publishArguments += "-p:Version=$Version"
}

dotnet @publishArguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish 失败，退出代码：$LASTEXITCODE"
}

if ($Configuration -ne "Debug") {
    Get-ChildItem $publishDirectory -Filter "*.pdb" -Recurse | Remove-Item -Force
}

Copy-Item (Join-Path $repositoryRoot "README.md") (Join-Path $publishDirectory "README.md")

if (Test-Path $archivePath) {
    Remove-Item $archivePath -Force
}

Compress-Archive -Path (Join-Path $publishDirectory "*") -DestinationPath $archivePath -CompressionLevel Optimal
Write-Host "发布完成：$archivePath"
