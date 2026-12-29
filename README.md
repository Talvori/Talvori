![Talvori for Windows](media/banner.png)

# Talvori

[فارسی](README.fa.md) · [Website](https://talvori.github.io/) · [User guide](https://talvori.github.io/guide.html#en) · [Release notes](https://github.com/Talvori/Talvori/releases)

A Windows file manager with folder sizes in the file list. Compare two directories, preview a document and find duplicate files without leaving your workspace.

**[Download the x64 installer](https://github.com/Talvori/Talvori/releases/download/v1.3.0/Talvori-1.3.0-Setup-x64.exe)** · [Portable ZIP](https://github.com/Talvori/Talvori/releases/download/v1.3.0/Talvori-1.3.0-Portable-x64.zip) · [SHA-256](https://github.com/Talvori/Talvori/releases/download/v1.3.0/SHA256SUMS.txt)

Windows 10/11 x64 with .NET Framework 4.8. HTML rendering needs the Microsoft Edge WebView2 Runtime. Packages are unsigned. Install for the current user or extract the entire ZIP and run `Talvori.exe`. Both builds store preferences and pinned folders in `%LOCALAPPDATA%\OrbitExplorer`.

![Folder sizes and inspector](media/light.png)

## Try it

Use the sidebar Recycle Bin to filter deleted items, restore a selection or empty the entire bin. Right-click a file for Open With, permissions, attributes, shortcuts and SHA-256. Open With applies once. Permission changes use your current account. When names collide, keep both or skip. Replace is offered for individual regular files. Existing folders are kept separate.

| Action | Shortcut |
| --- | --- |
| Filter the current folder, then press Enter to include subfolders | Ctrl + F |
| New window or reopen a closed folder | Ctrl + N / Ctrl + Shift + T |
| Copy paths or invert selection | Ctrl + Shift + C / Ctrl + I |
| Open a location | Ctrl + L |
| Open or close a tab | Ctrl + T / Ctrl + W |
| Toggle two panes | F6 |
| Toggle the inspector or gallery | Alt + P / Ctrl + G |
| Recalculate folder sizes | F5 |
| Show hidden items | Ctrl + H |
| Settings or offline help | Ctrl + , / F1 |

Select several items and press F2 to preview numbered names while keeping extensions. Right-click to copy or move to a folder. Search with *.py, file?.txt or modified:2026-12-29. Ctrl+I inverts selection. Ctrl+Shift+T reopens the active folder of a closed tab.

Try `ext:pdf >5mb -draft`. Open **More tools** to compare folders or find nonempty duplicate files by size and SHA-256. A ≥ prefix marks partial totals. Search results containing both folders and their children can overlap.

## Make it yours

Choose a theme, accent, density, startup folder, sort order, search delay, scan concurrency, refresh interval, media volume and HTML source preference. Restart after changing the interface language. Some advanced dialogs remain in English.

![Settings](media/settings.png)

## Build and test

On x64 Windows with .NET Framework 4.8 and Windows metadata installed, run `src\build.cmd` from the repository root. The executable, guide, notice and WebView2 SDK dependencies are written to `dist`. Build the installer with Inno Setup 6.5+ using `ISCC release\setup.iss`.

The shell integration test `tests/shell.ps1` recycles and restores a unique temporary file and tests conflict choices on temporary copies.

Run these scripts individually in PowerShell 7 on an interactive Windows desktop after building. They create sample files under the temporary directory.

- `./tests/smoke.ps1` checks settings persistence, folder icons, resize behavior and file watchers.
- `./tests/page.ps1` checks WebView2 rendering, desktop sizing and disposal.
- `./tests/transfer.ps1` exercises copy, pause, resume, cancellation and move.

## Credits

© 2026 Talvori. All rights reserved. Source is public for inspection. [WebView2 SDK terms](src/webview/LICENSE.txt) apply to the bundled Microsoft components. [Farsi installer translation](https://github.com/jrsoftware/issrc/blob/main/Files/Languages/Unofficial/Farsi.isl) by the Inno Setup translation contributors.
