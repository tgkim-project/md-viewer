<#
.SYNOPSIS
  MD Viewer 배포용 실행 파일을 만든다.

.PARAMETER SelfContained
  지정하면 .NET 런타임을 포함한 단일 exe(약 70MB)를 만든다.
  지정하지 않으면 .NET 9 Desktop Runtime 이 설치된 PC 용 단일 exe(수 MB)를 만든다.

.EXAMPLE
  .\build.ps1
  .\build.ps1 -SelfContained
#>
param(
    [switch]$SelfContained,
    [string]$Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src\MdViewer\MdViewer.csproj'
$kind = if ($SelfContained) { 'self-contained' } else { 'framework-dependent' }
$out = Join-Path $PSScriptRoot "publish\$Runtime-$kind"

dotnet publish $project -c Release -r $Runtime `
    --self-contained:$($SelfContained.IsPresent) `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=$($SelfContained.IsPresent) `
    -p:DebugType=none `
    -o $out

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host ""
Write-Host "완료: $out\MdViewer.exe" -ForegroundColor Green
