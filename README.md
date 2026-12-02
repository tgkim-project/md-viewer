# <img src="src/MdViewer/Assets/app-256.png" width="40" align="top" /> MD Viewer

[![Release](https://img.shields.io/github/v/release/tgkim-project/md-viewer?label=release)](https://github.com/tgkim-project/md-viewer/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/tgkim-project/md-viewer/total?label=downloads)](https://github.com/tgkim-project/md-viewer/releases)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Platform](https://img.shields.io/badge/platform-Windows%20x64-0078D6)
[![Last commit](https://img.shields.io/github/last-commit/tgkim-project/md-viewer)](https://github.com/tgkim-project/md-viewer/commits/main)
[![CI](https://github.com/tgkim-project/md-viewer/actions/workflows/ci.yml/badge.svg)](https://github.com/tgkim-project/md-viewer/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/github/license/tgkim-project/md-viewer)](LICENSE)

**한국어** | [English](README.en.md)

Markdown(`.md`) 문서를 GitHub 스타일로 보여 주는 Windows 데스크톱 뷰어입니다 (WPF / .NET 10, WebView2).

![MD Viewer 화면](docs/images/screenshot-ko.png)

## 다운로드

[**Releases**](https://github.com/tgkim-project/md-viewer/releases/latest)에서 `MdViewer.exe` 를 내려받아 바로 실행하세요.
.NET 설치가 필요 없는 자체 포함 단일 파일(Windows x64)입니다. 실행 파일은 저장소에 넣지 않고 Releases 로만 배포합니다.

화면 표시에 [Microsoft Edge WebView2 런타임](https://developer.microsoft.com/microsoft-edge/webview2/)을 씁니다. Windows 11 에는 기본으로 설치되어 있고, 없으면 처음 실행할 때 설치 페이지를 안내합니다.

> [!NOTE]
> **처음 실행할 때 "Windows의 PC 보호" 창이 뜨면**
> 코드 서명이 없는 프로그램이라 Microsoft Defender SmartScreen 경고가 나올 수 있습니다.
> 창에서 **추가 정보** → **실행**을 누르면 되고, 한 번 실행한 뒤에는 다시 묻지 않습니다.
> 내려받은 파일이 걱정되면 소스에서 직접 빌드할 수 있습니다 ([개발](#개발) 참고).

## 주요 기능

- **GitHub 스타일 렌더링**: 표, 작업 목록, 각주, 정의 목록, 이모지, 형광펜, `> [!NOTE]` 같은 알림 블록
- **코드 강조**: 코드 블록 문법 강조(highlight.js 내장, 인터넷 연결 불필요)와 복사 버튼
- **목차**: 제목으로 만든 사이드바 목차. 지금 읽는 위치를 표시 (`Ctrl+B` 로 표시/숨기기). 오른쪽 끝을 끌어 너비 조절, 두 번 클릭하면 기본 너비
- **자동 새로 고침**: 편집기에서 저장하면 스크롤 위치를 유지한 채 바로 반영
- **링크**: 다른 `.md` 문서 링크(`other.md#제목` 포함)는 뷰어 안에서 열고 이전/다음 문서로 이동. 한글 제목 앵커(`#두-번째-제목`)도 GitHub 와 같은 방식. 웹 링크는 기본 브라우저로 열기
- **이미지**: 상대 경로와 `../` 상위 폴더 경로, 원격 이미지
- **파일**: 열기, 최근 파일, 창에 끌어다 놓기, `MdViewer.exe 파일.md` 처럼 실행 인자로 열기. UTF-8 / UTF-16 / CP949(EUC-KR) 자동 감지
- **보기**: 찾기, 확대/축소, 인쇄 및 PDF로 저장 (머리글에 파일 이름, 바닥글에 쪽 번호)
- **테마**: 시스템 / 밝게 / 어둡게
- **언어**: 한국어 / English (재시작 없이 바로 바뀜)
- **연결 프로그램 등록**: [도구] 메뉴에서 `.md` 파일의 '연결 프로그램'에 등록 (관리자 권한 불필요)
- **안전**: 문서 안의 스크립트는 실행하지 않음 (Content-Security-Policy 적용)

## 설정

[도구] → **설정** (`Ctrl+,`)에서 언어, 테마, 목차 표시, 자동 새로 고침, '연결 프로그램' 등록을 바꿀 수 있습니다 (언어·테마·목차·확대는 [보기] 메뉴에서도 가능). 바꾸는 즉시 적용되고, 창 크기·최근 파일과 함께 `%APPDATA%\MdViewer\settings.json` 에 저장되어 다음 실행 때 복원됩니다.

<img src="docs/images/settings-ko.png" width="480" alt="설정 창" />

## 단축키

| 키 | 동작 |
|---|---|
| `Ctrl+O` | 파일 열기 |
| `F5` / `Ctrl+R` | 새로 고침 |
| `Ctrl+B` | 목차 표시/숨기기 |
| `Ctrl+F` | 찾기 |
| `Ctrl+P` | 인쇄 / PDF로 저장 |
| `Alt+←` / `Alt+→` | 이전 / 다음 문서 |
| `Ctrl+휠`, `Ctrl++` / `Ctrl+-` / `Ctrl+0` | 확대 / 축소 / 원래 크기 |
| `Ctrl+,` | 설정 |
| `Ctrl+W` | 종료 |

## 개발

빌드에는 [.NET 10 SDK](https://dotnet.microsoft.com/download)가 필요합니다. 설계는 [DESIGN.md](DESIGN.md) 참고.

```powershell
dotnet run --project src/MdViewer -- samples/sample.md   # 실행
dotnet test                                              # 테스트
```

### 배포 (Releases)

```powershell
.\release.ps1 -Message "변경 내용" -Version 1.3.0 -Push -GitHubRelease
```

테스트 → 버전 변경 → 자체 포함 exe 생성(`publish\MdViewer.exe`) → 커밋 → push → GitHub Release(`v1.3.0`)에 exe 첨부 순서로 진행합니다.
`-Version` 을 빼면 지금 버전 그대로, `-GitHubRelease` 를 빼면 Releases는 건드리지 않습니다.

- exe 는 저장소에 커밋하지 않습니다 (`publish/` 는 `.gitignore` 대상). 배포 파일은 Releases 첨부 파일뿐입니다.
- 예전 버전의 릴리스는 그대로 남깁니다. 같은 버전을 다시 올릴 때만 그 릴리스와 태그를 지우고 새로 만듭니다.
- GitHub Release에는 [GitHub CLI](https://cli.github.com/)(`gh`)가 필요하며, 처음 한 번 `gh auth login` 으로 로그인합니다.
- 앱 아이콘은 `tools/make-icon.ps1` 로 다시 만들 수 있습니다.
- 화면 문구는 `src/MdViewer/Localization/Strings.cs` 에 한국어·영어로 함께 있습니다. 새 문구는 양쪽에 같은 키로 넣으세요 (테스트가 확인).

## 라이선스

[MIT](LICENSE)

함께 포함된 오픈 소스: [Markdig](https://github.com/xoofx/markdig) (BSD 2-Clause), [highlight.js](https://highlightjs.org/) (BSD 3-Clause, `src/MdViewer/Assets/highlight.LICENSE.txt`), [WebView2 SDK](https://www.nuget.org/packages/Microsoft.Web.WebView2)
