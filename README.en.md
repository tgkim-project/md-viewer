# <img src="src/MdViewer/Assets/app-256.png" width="40" align="top" /> MD Viewer

[![Release](https://img.shields.io/github/v/release/tgkim-project/md-viewer?label=release)](https://github.com/tgkim-project/md-viewer/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/tgkim-project/md-viewer/total?label=downloads)](https://github.com/tgkim-project/md-viewer/releases)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Platform](https://img.shields.io/badge/platform-Windows%20x64-0078D6)
[![Last commit](https://img.shields.io/github/last-commit/tgkim-project/md-viewer)](https://github.com/tgkim-project/md-viewer/commits/main)
[![CI](https://github.com/tgkim-project/md-viewer/actions/workflows/ci.yml/badge.svg)](https://github.com/tgkim-project/md-viewer/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/github/license/tgkim-project/md-viewer)](LICENSE)

[한국어](README.md) | **English**

A Windows desktop viewer that renders Markdown (`.md`) files in GitHub style (WPF / .NET 10, WebView2).

![MD Viewer screenshot](docs/images/screenshot-en.png)

## Download

Get `MdViewer.exe` from [**Releases**](https://github.com/tgkim-project/md-viewer/releases/latest) and run it.
It is a self-contained single file for Windows x64 — no .NET installation needed. The executable is distributed only through Releases, not committed to the repository.

The app uses the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/), which ships with Windows 11. If it is missing, the app points you to the download page on first launch.

> [!NOTE]
> **If "Windows protected your PC" appears on first launch**
> The app is not code-signed, so Microsoft Defender SmartScreen may show a warning.
> Click **More info** → **Run anyway**; Windows won't ask again for that file.
> If you'd rather not run a downloaded binary, you can build it from source (see [Development](#development)).

## Features

- **GitHub-style rendering**: tables, task lists, footnotes, definition lists, emoji, highlights and alert blocks such as `> [!NOTE]`
- **Syntax highlighting**: code blocks highlighted with a bundled highlight.js (works offline), plus a copy button
- **Table of contents**: sidebar built from headings that tracks where you are (`Ctrl+B` to toggle). Drag its right edge to resize; double-click to reset
- **Live reload**: saving the file in your editor updates the view instantly and keeps the scroll position
- **Links**: links to other `.md` files (including `other.md#heading`) open in the viewer with back/forward navigation. Non-ASCII heading anchors follow GitHub's rules. Web links open in your default browser
- **Images**: relative paths, `../` parent folders and remote images
- **Files**: open, recent files, drag and drop, or pass a path on the command line (`MdViewer.exe file.md`). UTF-8 / UTF-16 / CP949 (EUC-KR) are detected automatically
- **View**: find, zoom, print and save as PDF (file name in the header, page numbers in the footer)
- **Themes**: system / light / dark
- **Language**: 한국어 / English (switches instantly, no restart)
- **"Open with" registration**: register for `.md` files from the Tools menu (no admin rights needed)
- **Safe by default**: scripts inside documents never run (Content-Security-Policy)

## Settings

Open **Tools → Settings** (`Ctrl+,`) to change the language, theme, table of contents, live reload and "Open with" registration (language, theme, table of contents and zoom are also in the View menu). Changes apply immediately and are saved — together with the window size and recent files — to `%APPDATA%\MdViewer\settings.json`, then restored on the next start.

<img src="docs/images/settings-en.png" width="480" alt="Settings window" />

## Keyboard shortcuts

| Key | Action |
|---|---|
| `Ctrl+O` | Open file |
| `F5` / `Ctrl+R` | Reload |
| `Ctrl+B` | Toggle table of contents |
| `Ctrl+F` | Find |
| `Ctrl+P` | Print / save as PDF |
| `Alt+←` / `Alt+→` | Previous / next document |
| `Ctrl+wheel`, `Ctrl++` / `Ctrl+-` / `Ctrl+0` | Zoom in / out / reset |
| `Ctrl+,` | Settings |
| `Ctrl+W` | Exit |

## Development

Building requires the [.NET 10 SDK](https://dotnet.microsoft.com/download). See [DESIGN.md](DESIGN.md) (Korean) for the design.

```powershell
dotnet run --project src/MdViewer -- samples/sample.en.md   # run
dotnet test                                                 # test
```

### Release

```powershell
.\release.ps1 -Message "what changed" -Version 1.3.0 -Push -GitHubRelease
```

Runs tests → bumps the version → builds the self-contained exe (`publish\MdViewer.exe`) → commits → pushes → creates a GitHub Release (`v1.3.0`) with the exe attached.
Omit `-Version` to keep the current version, and `-GitHubRelease` to leave Releases untouched.

- The exe is never committed (`publish/` is in `.gitignore`); Release assets are the only binaries.
- Earlier releases are kept. Only when re-releasing the same version are that release and its tag replaced.
- GitHub Releases need the [GitHub CLI](https://cli.github.com/) (`gh`); run `gh auth login` once.
- The app icon can be regenerated with `tools/make-icon.ps1`.
- UI text lives in `src/MdViewer/Localization/Strings.cs` in both Korean and English. Add new text to both with the same key (a test checks this).

## License

[MIT](LICENSE)

Bundled open source: [Markdig](https://github.com/xoofx/markdig) (BSD 2-Clause), [highlight.js](https://highlightjs.org/) (BSD 3-Clause, `src/MdViewer/Assets/highlight.LICENSE.txt`), [WebView2 SDK](https://www.nuget.org/packages/Microsoft.Web.WebView2)
