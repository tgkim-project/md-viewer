# MD Viewer

[![Release](https://img.shields.io/github/v/release/tgkim-project/md-viewer?label=release)](https://github.com/tgkim-project/md-viewer/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/tgkim-project/md-viewer/total?label=downloads)](https://github.com/tgkim-project/md-viewer/releases)
![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)
![Platform](https://img.shields.io/badge/platform-Windows%20x64-0078D6)
[![Last commit](https://img.shields.io/github/last-commit/tgkim-project/md-viewer)](https://github.com/tgkim-project/md-viewer/commits/main)

Windows 용 Markdown(`.md`) 파일 뷰어입니다. WPF + WebView2 로 만들었고, [Markdig](https://github.com/xoofx/markdig) 로 렌더링합니다.

## 기능

- GitHub 스타일 렌더링: 표, 작업 목록, 각주, 정의 목록, 이모지, 형광펜, `[!NOTE]` 같은 알림 블록
- 코드 블록 문법 강조([highlight.js](https://highlightjs.org/), 오프라인 내장)와 복사 버튼
- 목차 사이드바: 현재 읽는 위치를 표시합니다 (`Ctrl+B`)
- **파일 자동 새로 고침**: 편집기에서 저장하면 스크롤 위치를 유지한 채 바로 반영됩니다
- 상대 경로 이미지 및 `../` 상위 폴더 참조 지원
- 다른 `.md` 문서로 가는 링크(`other.md#제목` 포함)는 뷰어 안에서 열고, 이전/다음 문서로 이동합니다 (`Alt+←` / `Alt+→`)
- 한글 제목 앵커(`#두-번째-제목`)는 GitHub 와 같은 방식으로 만듭니다
- 밝게 / 어둡게 / 시스템 설정 따르기 테마
- 찾기(`Ctrl+F`), 확대/축소(`Ctrl+휠`), 인쇄 및 PDF 저장(`Ctrl+P`)
- 최근 파일 목록, 창 크기와 테마 설정 기억
- 파일을 창에 끌어다 놓아 열기, 명령줄 인수로 열기 (`MdViewer.exe 파일.md`)
- UTF-8 / UTF-16 / CP949(EUC-KR) 인코딩 자동 감지
- `.md` 파일의 '연결 프로그램'에 등록 (도구 메뉴, 관리자 권한 필요 없음)
- 문서 안의 스크립트는 실행하지 않습니다 (CSP 적용)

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
| `Ctrl+W` | 종료 |

## 실행 환경

- Windows 10 / 11 (x64)
- [Microsoft Edge WebView2 런타임](https://developer.microsoft.com/microsoft-edge/webview2/) (Windows 11 에는 기본 설치되어 있습니다)
- 프레임워크 의존형 빌드를 쓸 경우 [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0)

## 빌드

.NET 9 SDK 가 필요합니다.

```powershell
# 개발용 실행
dotnet run --project src/MdViewer -- samples/sample.md

# 배포용 단일 exe (.NET 9 Desktop Runtime 필요, 약 2MB)
.\build.ps1

# 런타임 포함 단일 exe (설치 없이 실행, 약 58MB)
.\build.ps1 -SelfContained
```

결과물은 `publish\` 폴더에 생성됩니다.

## 폴더 구조

```
src/MdViewer/
  App.xaml(.cs)          시작 처리 (명령줄 인수)
  MainWindow.xaml(.cs)   메뉴, WebView2 호스트, 파일 열기·감시·링크 처리
  MarkdownRenderer.cs    Markdig 파이프라인, 인코딩 감지
  AppSettings.cs         %APPDATA%\MdViewer\settings.json
  FileAssociation.cs     HKCU '연결 프로그램' 등록/해제
  MimeTypes.cs           로컬 파일 제공용 MIME 형식
  Assets/                index.html, app.css, app.js, highlight.js, 아이콘
samples/                 렌더링 확인용 샘플 문서
```

## 동작 방식

뷰어 페이지(`https://app.mdviewer/index.html`)와 문서가 참조하는 로컬 파일(`https://doc-xxxx.mdviewer/...`)은 모두 `WebResourceRequested` 에서 앱이 직접 응답합니다. 실제 네트워크 서버는 열지 않습니다. 문서 HTML 은 `PostWebMessageAsJson` 으로 페이지에 전달하므로 큰 파일도 다시 탐색하지 않고 갱신합니다.

## 라이선스

- highlight.js: BSD 3-Clause (`src/MdViewer/Assets/highlight.LICENSE.txt`)
- Markdig: BSD 2-Clause
