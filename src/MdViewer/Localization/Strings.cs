namespace MdViewer.Localization;

/// <summary>
/// 화면 문구 표. 키는 영어 식별자, 값은 언어별 문구.
/// 새 문구를 추가할 때는 En과 Ko 양쪽에 같은 키로 넣는다 (StringsTests가 확인).
/// {0} 같은 자리표시자는 string.Format 형식. 메뉴의 '_' 뒤 글자는 Alt 단축키.
/// Welcome_* 와 Web_* 는 웹 페이지(시작 화면, 복사 버튼, 목차)에 쓰이며 HTML 로 넣으므로 태그를 쓸 수 있다.
/// </summary>
public static class Strings
{
    public static readonly IReadOnlyDictionary<string, string> En = new Dictionary<string, string>
    {
        // 메뉴: 파일
        ["Menu_File"] = "_File",
        ["Menu_Open"] = "_Open...",
        ["Menu_Recent"] = "_Recent Files",
        ["Menu_RecentNone"] = "(None)",
        ["Menu_RecentClear"] = "_Clear List",
        ["Menu_Reload"] = "Re_load",
        ["Menu_OpenFolder"] = "Open File _Location",
        ["Menu_OpenEditor"] = "Open in _Default Editor",
        ["Menu_Print"] = "_Print / Save as PDF...",
        ["Menu_Exit"] = "E_xit",

        // 메뉴: 이동
        ["Menu_Go"] = "_Go",
        ["Menu_Back"] = "_Back",
        ["Menu_Forward"] = "_Forward",

        // 메뉴: 보기
        ["Menu_View"] = "_View",
        ["Menu_Toc"] = "_Table of Contents",
        ["Menu_Theme"] = "T_heme",
        ["Theme_System"] = "Use _System Setting",
        ["Theme_Light"] = "_Light",
        ["Theme_Dark"] = "_Dark",
        ["Menu_Language"] = "_Language",
        ["Lang_System"] = "Use _System Setting",
        ["Lang_Korean"] = "한국어 (_Korean)",
        ["Lang_English"] = "_English",
        ["Menu_ZoomIn"] = "Zoom _In",
        ["Menu_ZoomOut"] = "Zoom _Out",
        ["Menu_ZoomReset"] = "_Reset Zoom",
        ["Menu_Find"] = "_Find...",

        // 메뉴: 도구, 도움말
        ["Menu_Tools"] = "_Tools",
        ["Menu_Associate"] = "_Add to \"Open with\" for .md Files",
        ["Menu_Unassociate"] = "_Unregister",
        ["Menu_Help"] = "_Help",
        ["Menu_About"] = "_About MD Viewer",
        ["Menu_Settings"] = "_Settings...",

        // 설정 창
        ["Settings_Title"] = "Settings",
        ["Settings_Appearance"] = "Appearance",
        ["Settings_Language"] = "Language",
        ["Settings_LangSystem"] = "System default",
        ["Settings_LangKorean"] = "한국어 (Korean)",
        ["Settings_LangEnglish"] = "English",
        ["Settings_Theme"] = "Theme",
        ["Settings_ThemeSystem"] = "System default",
        ["Settings_ThemeLight"] = "Light",
        ["Settings_ThemeDark"] = "Dark",
        ["Settings_Document"] = "Document",
        ["Settings_Toc"] = "Show table of contents",
        ["Settings_Toc_Desc"] = "Show a sidebar built from the headings that tracks where you are (Ctrl+B).",
        ["Settings_AutoReload"] = "Reload automatically when the file changes",
        ["Settings_AutoReload_Desc"] = "When you save the file in an editor, update the view and keep the scroll position.",
        ["Settings_Windows"] = "Windows integration",
        ["Settings_Assoc_On"] = "MD Viewer is in \"Open with\" for .md files.",
        ["Settings_Assoc_Off"] = "MD Viewer is not in \"Open with\" for .md files.",
        ["Settings_Register"] = "Register",
        ["Settings_Unregister"] = "Unregister",
        ["Settings_Assoc_Desc"] = "Applies to the current user only (no admin rights needed). To make it the default app, choose it with \"Always\" in Open with.",
        ["Settings_Close"] = "Close",

        // 상태 표시줄
        ["Status_Empty"] = "Open a file or drop one onto the window.",
        ["Status_Info"] = "{0}  ·  Modified {1}",
        ["Status_FindHint"] = "Click the document, then press Ctrl+F to open the find bar.",
        ["Loading"] = "Loading...",

        // 대화상자
        ["Dlg_OpenTitle"] = "Open Markdown File",
        ["Dlg_Filter"] = "Markdown files (*.md;*.markdown;*.mdown;*.mkd)|*.md;*.markdown;*.mdown;*.mkd;*.mkdn;*.mdwn|Text files (*.txt)|*.txt|All files (*.*)|*.*",
        ["WebView2_Missing_Short"] = "Microsoft Edge WebView2 Runtime is required.",
        ["WebView2_Missing"] = "MD Viewer needs the Microsoft Edge WebView2 Runtime.\nOpen the download page?",
        ["WebView2_InitFailed"] = "Failed to initialize WebView2: {0}",
        ["Err_FileNotFound"] = "File not found.\n{0}",
        ["Err_ReadFile"] = "Cannot read the file",
        ["Err_CannotOpen"] = "Cannot open: {0}\n{1}",
        ["Link_OpenFile"] = "Open this file with its default program?\n\n{0}",
        ["Link_NotFound"] = "The link target was not found.\n{0}",
        ["Link_OpenExternal"] = "Open this link with an external program?\n\n{0}",
        ["Assoc_TypeName"] = "Markdown Document",
        ["Assoc_Done"] = "MD Viewer was added to \"Open with\" for .md / .markdown files for the current user.\n\n" +
                         "To make it the default app, right-click a .md file → Open with → Choose another app → " +
                         "select MD Viewer and click \"Always\".",
        ["Assoc_Failed"] = "Registration failed: {0}",
        ["Unassoc_Done"] = "MD Viewer was removed from \"Open with\".",
        ["Unassoc_Failed"] = "Unregistering failed: {0}",
        ["About_Title"] = "About MD Viewer",
        ["About_Text"] = "MD Viewer {0}\n\nMarkdown viewer for Windows\n\nRendering: Markdig\nSyntax highlighting: highlight.js\nWebView2 Runtime: {1}",

        // 시작 화면 (HTML)
        ["Welcome_Lead"] = "Open a Markdown file to get started.",
        ["Welcome_Drop"] = "Drop a .md file here or press <b>Ctrl+O</b>.",
        ["Welcome_Open"] = "Open file",
        ["Welcome_Reload"] = "Reload (also reloads automatically when the file changes)",
        ["Welcome_Toc"] = "Show/hide table of contents",
        ["Welcome_Find"] = "Find",
        ["Welcome_Print"] = "Print / save as PDF",
        ["Welcome_History"] = "Previous/next document",
        ["Welcome_Wheel"] = "wheel",
        ["Welcome_Zoom"] = "Zoom in/out",

        // 웹 페이지
        ["Web_Toc"] = "Contents",
        ["Web_NoHeadings"] = "No headings",
        ["Web_Copy"] = "Copy",
        ["Web_Copied"] = "Copied",
        ["Web_TocResize"] = "Drag to resize the table of contents. Double-click to reset.",
    };

    public static readonly IReadOnlyDictionary<string, string> Ko = new Dictionary<string, string>
    {
        // 메뉴: 파일
        ["Menu_File"] = "파일(_F)",
        ["Menu_Open"] = "열기(_O)...",
        ["Menu_Recent"] = "최근 파일(_R)",
        ["Menu_RecentNone"] = "(없음)",
        ["Menu_RecentClear"] = "목록 지우기(_C)",
        ["Menu_Reload"] = "새로 고침(_L)",
        ["Menu_OpenFolder"] = "파일 위치 열기(_E)",
        ["Menu_OpenEditor"] = "기본 편집기로 열기(_D)",
        ["Menu_Print"] = "인쇄 / PDF로 저장(_P)...",
        ["Menu_Exit"] = "종료(_X)",

        // 메뉴: 이동
        ["Menu_Go"] = "이동(_G)",
        ["Menu_Back"] = "뒤로(_B)",
        ["Menu_Forward"] = "앞으로(_F)",

        // 메뉴: 보기
        ["Menu_View"] = "보기(_V)",
        ["Menu_Toc"] = "목차(_T)",
        ["Menu_Theme"] = "테마(_H)",
        ["Theme_System"] = "시스템 설정 따르기(_S)",
        ["Theme_Light"] = "밝게(_L)",
        ["Theme_Dark"] = "어둡게(_D)",
        ["Menu_Language"] = "언어(_L)",
        ["Lang_System"] = "시스템 설정 따르기(_S)",
        ["Lang_Korean"] = "한국어(_K)",
        ["Lang_English"] = "_English (영어)",
        ["Menu_ZoomIn"] = "확대(_I)",
        ["Menu_ZoomOut"] = "축소(_O)",
        ["Menu_ZoomReset"] = "원래 크기(_R)",
        ["Menu_Find"] = "찾기(_F)...",

        // 메뉴: 도구, 도움말
        ["Menu_Tools"] = "도구(_T)",
        ["Menu_Associate"] = ".md 파일 '연결 프로그램'에 등록(_A)",
        ["Menu_Unassociate"] = "등록 해제(_U)",
        ["Menu_Help"] = "도움말(_H)",
        ["Menu_About"] = "MD Viewer 정보(_A)",
        ["Menu_Settings"] = "설정(_S)...",

        // 설정 창
        ["Settings_Title"] = "설정",
        ["Settings_Appearance"] = "화면",
        ["Settings_Language"] = "언어",
        ["Settings_LangSystem"] = "시스템 설정 따름",
        ["Settings_LangKorean"] = "한국어",
        ["Settings_LangEnglish"] = "English (영어)",
        ["Settings_Theme"] = "테마",
        ["Settings_ThemeSystem"] = "시스템 설정 따름",
        ["Settings_ThemeLight"] = "밝게",
        ["Settings_ThemeDark"] = "어둡게",
        ["Settings_Document"] = "문서",
        ["Settings_Toc"] = "목차 표시",
        ["Settings_Toc_Desc"] = "제목으로 만든 사이드바 목차를 보여 주고 지금 읽는 위치를 표시합니다 (Ctrl+B).",
        ["Settings_AutoReload"] = "파일이 바뀌면 자동으로 새로 고침",
        ["Settings_AutoReload_Desc"] = "편집기에서 저장하면 스크롤 위치를 유지한 채 바로 반영합니다.",
        ["Settings_Windows"] = "Windows 연결",
        ["Settings_Assoc_On"] = ".md 파일의 '연결 프로그램'에 등록되어 있습니다.",
        ["Settings_Assoc_Off"] = ".md 파일의 '연결 프로그램'에 등록되어 있지 않습니다.",
        ["Settings_Register"] = "등록",
        ["Settings_Unregister"] = "해제",
        ["Settings_Assoc_Desc"] = "현재 사용자 계정에만 적용됩니다 (관리자 권한 불필요). 기본 앱으로 쓰려면 연결 프로그램에서 MD Viewer 를 고르고 '항상'을 누르세요.",
        ["Settings_Close"] = "닫기",

        // 상태 표시줄
        ["Status_Empty"] = "파일을 열거나 창에 끌어다 놓으세요.",
        ["Status_Info"] = "{0}  ·  수정 {1}",
        ["Status_FindHint"] = "본문을 클릭한 뒤 Ctrl+F 를 눌러 찾기 막대를 여세요.",
        ["Loading"] = "불러오는 중...",

        // 대화상자
        ["Dlg_OpenTitle"] = "Markdown 파일 열기",
        ["Dlg_Filter"] = "Markdown 파일 (*.md;*.markdown;*.mdown;*.mkd)|*.md;*.markdown;*.mdown;*.mkd;*.mkdn;*.mdwn|텍스트 파일 (*.txt)|*.txt|모든 파일 (*.*)|*.*",
        ["WebView2_Missing_Short"] = "Microsoft Edge WebView2 런타임이 필요합니다.",
        ["WebView2_Missing"] = "이 프로그램을 실행하려면 Microsoft Edge WebView2 런타임이 필요합니다.\n다운로드 페이지를 여시겠습니까?",
        ["WebView2_InitFailed"] = "WebView2 초기화 실패: {0}",
        ["Err_FileNotFound"] = "파일을 찾을 수 없습니다.\n{0}",
        ["Err_ReadFile"] = "파일을 읽을 수 없습니다",
        ["Err_CannotOpen"] = "열 수 없습니다: {0}\n{1}",
        ["Link_OpenFile"] = "다음 파일을 기본 프로그램으로 여시겠습니까?\n\n{0}",
        ["Link_NotFound"] = "링크 대상을 찾을 수 없습니다.\n{0}",
        ["Link_OpenExternal"] = "외부 프로그램으로 다음 링크를 여시겠습니까?\n\n{0}",
        ["Assoc_TypeName"] = "Markdown 문서",
        ["Assoc_Done"] = "현재 사용자 계정에 .md / .markdown 파일의 '연결 프로그램'으로 MD Viewer 를 등록했습니다.\n\n" +
                         "기본 앱으로 지정하려면 .md 파일을 마우스 오른쪽 단추로 클릭 → 연결 프로그램 → 다른 앱 선택 → " +
                         "MD Viewer 선택 후 '항상'을 누르세요.",
        ["Assoc_Failed"] = "등록 실패: {0}",
        ["Unassoc_Done"] = "연결 프로그램 등록을 해제했습니다.",
        ["Unassoc_Failed"] = "해제 실패: {0}",
        ["About_Title"] = "MD Viewer 정보",
        ["About_Text"] = "MD Viewer {0}\n\nWindows 용 Markdown 뷰어\n\n렌더링: Markdig\n코드 강조: highlight.js\nWebView2 런타임: {1}",

        // 시작 화면 (HTML)
        ["Welcome_Lead"] = "Markdown 파일을 열어 보세요.",
        ["Welcome_Drop"] = "여기에 .md 파일을 끌어다 놓거나 <b>Ctrl+O</b> 를 누르세요.",
        ["Welcome_Open"] = "파일 열기",
        ["Welcome_Reload"] = "새로 고침 (파일이 바뀌면 자동으로 새로 고침)",
        ["Welcome_Toc"] = "목차 표시/숨기기",
        ["Welcome_Find"] = "찾기",
        ["Welcome_Print"] = "인쇄 / PDF로 저장",
        ["Welcome_History"] = "이전/다음 문서",
        ["Welcome_Wheel"] = "휠",
        ["Welcome_Zoom"] = "확대/축소",

        // 웹 페이지
        ["Web_Toc"] = "목차",
        ["Web_NoHeadings"] = "제목이 없습니다",
        ["Web_Copy"] = "복사",
        ["Web_Copied"] = "복사됨",
        ["Web_TocResize"] = "끌어서 목차 너비를 조절합니다. 두 번 클릭하면 기본 너비로 돌아갑니다.",
    };
}
