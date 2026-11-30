<#
.SYNOPSIS
  MdViewer.exe(자체 포함 단일 파일)를 새로 만들어 GitHub Releases 에 올린다.
  exe 는 저장소에 커밋하지 않는다 (publish\ 폴더에만 만들고, 릴리스 첨부 파일로만 배포).

.EXAMPLE
  .\release.ps1 -Message "새 기능" -Version 1.3.0 -Push -GitHubRelease
  버전을 1.3.0 으로 올려 빌드·커밋·push 한 뒤 GitHub Releases 에 v1.3.0 으로 exe 를 올린다.

.EXAMPLE
  .\release.ps1 -Message "목차 개선" -Push
  릴리스 없이 변경 사항만 커밋·push 한다 (exe 는 빌드해서 테스트만 한다).

.NOTES
  - GitHub Release 는 GitHub CLI(gh)로 만든다. 처음 한 번 'gh auth login' 으로 로그인해야 한다.
  - 같은 태그의 릴리스가 이미 있으면 지우고 다시 만든다. 다른 버전의 예전 릴리스는 그대로 둔다.
  - 커밋할 변경이 없으면 커밋은 건너뛰고, 릴리스는 지금 HEAD 를 가리킨다.
#>
param(
    [Parameter(Mandatory = $true)][string]$Message,
    [switch]$Push,
    # 앱 버전(예: 1.3.0). 주면 csproj의 <Version>을 바꾼 뒤 빌드한다. 안 주면 지금 버전 그대로.
    [string]$Version,
    # push 후 GitHub Releases에 v버전 으로 exe를 올린다 (gh 필요)
    [switch]$GitHubRelease
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$exeName = 'MdViewer.exe'
$csproj = Join-Path $PSScriptRoot 'src\MdViewer\MdViewer.csproj'
$publishDir = Join-Path $PSScriptRoot 'publish'

if ($GitHubRelease) {
    if (-not $Push) { throw '-GitHubRelease 는 -Push 와 함께 써야 합니다 (릴리스 태그가 push된 커밋을 가리켜야 함).' }
    if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw 'GitHub CLI(gh)가 없습니다. winget install GitHub.cli 후 gh auth login 하세요.' }
    & gh auth status *> $null
    if ($LASTEXITCODE -ne 0) { throw 'gh 로그인이 필요합니다. gh auth login 을 먼저 실행하세요.' }
}

# 버전 지정 시 csproj 갱신
$projXml = [IO.File]::ReadAllText($csproj)
if ($Version) {
    if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "버전 형식은 1.2.3 이어야 합니다: $Version" }
    $projXml = [regex]::Replace($projXml, '<Version>[^<]*</Version>', "<Version>$Version</Version>")
    [IO.File]::WriteAllText($csproj, $projXml, (New-Object Text.UTF8Encoding $false))
}
$appVersion = [regex]::Match($projXml, '<Version>([^<]*)</Version>').Groups[1].Value
if (-not $appVersion) { throw 'csproj에서 <Version>을 찾지 못했습니다.' }
Write-Host "버전: $appVersion"

function Invoke-Git {
    # git은 줄바꿈 경고 등을 stderr로 내보내는데, PowerShell 5.1은 이를 오류로 취급할 수 있다.
    # 결과(stdout)만 돌려주고 stderr는 화면에만 보여 준 뒤, 성공 여부는 종료 코드로 판단한다.
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $out = & git @args 2>&1 | ForEach-Object {
            if ($_ -is [System.Management.Automation.ErrorRecord]) {
                $text = $_.ToString()
                if ($text -notmatch 'LF will be replaced') { Write-Host $text -ForegroundColor DarkGray }
            }
            else { $_ }
        }
        $code = $LASTEXITCODE
    }
    finally { $ErrorActionPreference = $prev }
    if ($code -ne 0) { throw "git $($args -join ' ') 실패" }
    return $out
}

# 1) 테스트
dotnet test --nologo -v q
if ($LASTEXITCODE -ne 0) { throw '테스트 실패: 배포를 중단합니다.' }

# 2) 자체 포함 단일 exe 만들기 (.NET 설치 없이 실행, 압축). publish\ 는 .gitignore 대상이다.
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
dotnet publish src/MdViewer -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o $publishDir --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'publish 실패' }
$exePath = Join-Path $publishDir $exeName
Write-Host ("{0} 생성: {1:N1} MB ({2})" -f $exeName, ((Get-Item $exePath).Length / 1MB), $exePath)

# 3) 커밋 (메시지는 BOM 없는 UTF-8 파일로 넘겨 한글이 깨지지 않게 한다). 바뀐 것이 없으면 건너뛴다.
Invoke-Git add -A | Out-Null
& git diff --cached --quiet
if ($LASTEXITCODE -ne 0) {
    $msgFile = [IO.Path]::GetTempFileName()
    [IO.File]::WriteAllText($msgFile, $Message, (New-Object Text.UTF8Encoding $false))
    Invoke-Git commit -q -F $msgFile | Out-Null
    Remove-Item $msgFile
}
else {
    Write-Host '커밋할 변경 사항이 없어 커밋은 건너뜁니다.'
}
Invoke-Git log --oneline -5

# 4) push
$branch = (Invoke-Git rev-parse --abbrev-ref HEAD).Trim()
if ($Push) { Invoke-Git push origin $branch }

# 5) GitHub Release: v버전 태그로 릴리스를 만들고 exe 를 첨부한다
if ($GitHubRelease) {
    $originUrl = (Invoke-Git remote get-url origin).Trim()
    if ($originUrl -notmatch 'github\.com[:/](?<repo>[^/]+/[^/]+?)(\.git)?$') { throw "origin이 GitHub 저장소가 아닙니다: $originUrl" }
    $repo = $Matches['repo']
    $tag = "v$appVersion"

    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        # 같은 버전을 다시 올리는 경우에만 기존 릴리스·태그를 지운다
        & gh release view $tag --repo $repo *> $null
        if ($LASTEXITCODE -eq 0) {
            Write-Host "같은 버전의 기존 릴리스 삭제: $tag"
            & gh release delete $tag --repo $repo --yes --cleanup-tag
            if ($LASTEXITCODE -ne 0) { throw "릴리스 $tag 삭제 실패" }
        }
        & git ls-remote --exit-code --tags origin "refs/tags/$tag" *> $null
        if ($LASTEXITCODE -eq 0) { & git push origin ":refs/tags/$tag" 2>&1 | Out-Null }
        & git tag -d $tag 2>&1 | Out-Null

        $notes = [IO.Path]::GetTempFileName()
        $body = "$Message`n`n---`n**MdViewer.exe** 를 내려받아 바로 실행하세요. Windows x64, .NET 설치 필요 없음 (자체 포함 단일 파일)."
        [IO.File]::WriteAllText($notes, $body, (New-Object Text.UTF8Encoding $false))
        & gh release create $tag $exePath --repo $repo --target $branch --title "MD Viewer $tag" --notes-file $notes --latest
        $code = $LASTEXITCODE
        Remove-Item $notes
        if ($code -ne 0) { throw 'GitHub Release 생성 실패' }
    }
    finally { $ErrorActionPreference = $prev }

    & git fetch -q origin --tags 2>&1 | Out-Null
    Write-Host "GitHub Release: https://github.com/$repo/releases/tag/$tag"
}
