param(
    [switch]$SkipRestore
)

$ErrorActionPreference = 'Stop'

$solution = Join-Path -Path $PSScriptRoot -ChildPath '..\ExpressBooks.slnx'

if (-not $SkipRestore) {
    Write-Host '==> dotnet restore'
    dotnet restore $solution
}

Write-Host '==> dotnet build'
dotnet build $solution -c Release

Write-Host '==> dotnet test'
dotnet test $solution -c Release
