# MD Viewer — 설계 문서

Markdown 파일을 열면 GitHub 와 비슷한 모양으로 보여 주고, 편집기에서 저장할 때마다 바로 갱신되는 Windows 데스크톱 뷰어.

---

## 1. 목표 / 범위

| 구분 | 내용 |
|---|---|
| 필수 | `.md` 열기 → GitHub 스타일 렌더링 (표, 작업 목록, 각주, 알림 블록, 코드 강조) |
| 필수 | 상대 경로 이미지, 문서 간 링크, 한글 제목 앵커 |
| 필수 | 파일 변경 감지 후 자동 새로 고침 (스크롤 위치 유지) |
| 권장 | 목차, 테마, 한국어/영어 UI, 찾기, 인쇄/PDF, 최근 파일, 연결 프로그램 등록 |
| 비목표 | Markdown 편집기, 원격 저장소 탐색, 플러그인 |

---

## 2. 기술 스택

| 항목 | 선택 | 이유 |
|---|---|---|
| 언어/런타임 | C# / .NET 10 (LTS) | Windows 네이티브, 단일 exe 배포, 2028년 11월까지 지원 |
| UI 셸 | WPF | 메뉴·상태 표시줄·대화상자 |
| 본문 표시 | WebView2 (Edge) | HTML/CSS 렌더링 품질, 찾기·인쇄·확대 기본 제공 |
| Markdown 변환 | Markdig | CommonMark + GFM 확장, 빠름 |
| 코드 강조 | highlight.js (임베디드 리소스) | 오프라인 동작 |
| 테스트 | xUnit | 렌더러·인코딩·MIME 단위 테스트 |
| 배포 | `dotnet publish` 자체 포함 단일 파일 (win-x64), GitHub Releases 첨부 | 설치 없이 exe 하나로 실행, 저장소에는 바이너리를 두지 않음 |

---

## 3. 구조

```
src/MdViewer/
  App.xaml(.cs)          시작 처리 (명령줄 인수)
  MainWindow.xaml(.cs)   메뉴, WebView2 호스트, 파일 열기·감시·링크 처리, 기록(뒤로/앞으로)
  SettingsWindow.xaml(.cs) 설정 창 (언어, 테마, 목차, 자동 새로 고침, 연결 프로그램). 바꾸는 즉시 적용·저장
  MarkdownRenderer.cs    Markdig 파이프라인, 인코딩 감지
  AppSettings.cs         %APPDATA%\MdViewer\settings.json
  FileAssociation.cs     HKCU '연결 프로그램' 등록/해제
  MimeTypes.cs           로컬 파일 응답용 MIME 형식
  Localization/          Loc(현재 언어, XAML {l:Tr 키} 바인딩), Strings(한국어·영어 문구 표)
  Assets/                index.html, app.css, app.js, highlight.js, 아이콘
tests/MdViewer.Tests/    xUnit 테스트
tools/make-icon.ps1      아이콘 생성
release.ps1              테스트·exe 생성(publish/)·커밋·GitHub Release 첨부 (exe 는 커밋하지 않음)
```

---

## 4. 렌더링 흐름

```
.md 파일 ──ReadText(인코딩 감지)──▶ Markdig ──HTML 조각──▶ PostWebMessageAsJson
                                                             │
                     index.html + app.js (WebView2) ◀────────┘
                     · innerHTML 교체, highlight.js 적용, 복사 버튼, 목차 생성
                     · 자동 새로 고침이면 scrollY 유지, 링크 앵커가 있으면 그 위치로 이동
```

- 뷰어 페이지는 한 번만 열고, 문서가 바뀌면 메시지로 HTML 만 교체한다. 다시 탐색하지 않으므로 깜빡임이 없고 `NavigateToString` 의 2MB 제한도 없다.
- Markdig 파이프라인: `UseAutoIdentifiers(GitHub)` → `UseAdvancedExtensions` → 이모지 → YAML 앞머리.
  앵커 ID 확장을 먼저 GitHub 모드로 등록해야 한글 제목이 `section-1` 이 아니라 `두-번째-제목` 이 된다.

---

## 5. 가상 호스트와 로컬 파일

| 호스트 | 내용 | 응답 방식 |
|---|---|---|
| `https://app.mdviewer/` | index.html, css, js | 임베디드 리소스 |
| `https://doc-<해시>.mdviewer/` | 문서가 있는 드라이브(또는 UNC 공유) 루트 | 디스크 파일 |

- `<base href>` 를 문서 폴더(`https://doc-xxxx.mdviewer/Users/.../docs/`)로 바꾸므로 상대 경로와 `../` 가 그대로 풀린다.
- `SetVirtualHostNameToFolderMapping` 은 드라이브 루트(`C:\`) 매핑이 동작하지 않아, `WebResourceRequested` 에서 직접 파일을 읽어 응답한다. 루트 밖으로 나가는 경로는 거부한다.
- 실제 네트워크 서버는 열지 않는다.

---

## 6. 링크 처리

- `app.js` 가 모든 링크 클릭을 가로채 `#앵커` 는 페이지 안에서 스크롤하고, 나머지는 호스트로 보낸다.
- 호스트(`HandleLink`):
  - 로컬 `.md` → 뷰어에서 열기 (앵커 포함), 기록에 추가
  - 폴더 → `README.md` / `index.md` 가 있으면 열기, 없으면 탐색기
  - 그 밖의 로컬 파일 → 확인 후 기본 프로그램
  - `http(s)` / `mailto` → 기본 브라우저, 그 밖의 스킴 → 확인 후 열기
- `NavigationStarting` 에서 앱 페이지 밖으로의 이동은 모두 취소한다. 본문에 파일을 끌어다 놓으면 `file:///` 탐색이 일어나므로 여기서 가로채 연다.

---

## 7. 보안

- 문서 HTML 은 `innerHTML` 로 넣으므로 `<script>` 는 실행되지 않는다.
- index.html 에 CSP (`default-src 'none'; script-src https://app.mdviewer/; ...`) 를 걸어 `onerror=` 같은 인라인 이벤트 핸들러도 막는다. 이미지·미디어는 원격 주소를 허용한다.
- 릴리스 빌드에서는 개발자 도구를 끈다.

---

## 8. 화면 언어

- 문구는 `Strings.En` / `Strings.Ko` 표에 같은 키로 둔다. 테스트가 키와 `{0}` 자리표시자가 양쪽에서 같은지 확인한다.
- XAML 은 `{l:Tr 키}` 로 `Loc.Instance[키]` 에 바인딩하므로 언어를 바꾸면 메뉴가 바로 다시 그려진다.
  코드로 만든 문구(최근 파일 메뉴, 상태 표시줄, 시작 화면)는 `LanguageChanged` 에서 다시 만든다.
- 웹 페이지 문구(목차 제목, 복사 버튼)는 `{type:'lang'}` 메시지로 보낸다. 문서 본문의 `lang` 은 UI 언어와 무관하게 그대로 둔다.
- 설정값 `System` 은 Windows 표시 언어가 한국어면 한국어, 아니면 영어.

---

## 9. 자동 새로 고침

- 설정의 '자동 새로 고침'을 끄면 변경 이벤트를 무시한다 (`F5` 로 직접 새로 고침).
- `FileSystemWatcher` 로 문서 파일 하나를 감시한다 (`Changed`, `Created`, 이름 바꾸기로 저장하는 편집기를 위한 `Renamed`).
- 저장 중 여러 이벤트가 오므로 250ms 디바운스 후 다시 읽는다. 파일은 `FileShare.ReadWrite | Delete` 로 열어 편집기와 충돌하지 않게 한다.
