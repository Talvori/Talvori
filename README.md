<p align="center"><a href="README.md">English</a>　·　<a href="README.fa.md">فارسی</a></p>

![Talvori 1.5.0](media/banner.png)

<div dir="ltr">

# Talvori · File manager for Windows

See folder sizes, compare two folders and edit notes or code in one Windows file manager.

**[Download for Windows · 1.5.0](https://github.com/Talvori/Talvori/releases/download/v1.5.0/Talvori-1.5.0-Setup-x64.exe)**　·　[Portable ZIP](https://github.com/Talvori/Talvori/releases/download/v1.5.0/Talvori-1.5.0-Portable-x64.zip)　·　[SHA-256](https://github.com/Talvori/Talvori/releases/download/v1.5.0/SHA256SUMS.txt)

[Explore features](https://talvori.github.io/)　·　[User guide](https://talvori.github.io/guide.html#en)　·　[Release notes](https://github.com/Talvori/Talvori/releases/tag/v1.5.0)　·　[Report an issue](https://github.com/Talvori/Talvori/issues)

Windows 10 or 11 · x64 · .NET Framework 4.8

![Start with the folders you actually use](media/home.png)

Check free space across local drives, reopen frequent folders and pin files or folders. Home loads without scanning your whole profile. `Alt + Home`

## Jump straight to a file

| Shortcut or query | What it does |
|---|---|
| `Ctrl + F` | Filter this folder. Press Enter to include subfolders. From Home, search starts in the user profile. |
| `ext:pdf >5mb -draft` | Find PDFs over 5 MiB and skip names containing draft. |
| `S · S · S` | Repeat a letter to cycle through matching names. Type a prefix quickly for a closer match. |
| `Ctrl + Shift + T` | Reopen a closed folder tab. |
| `Ctrl + L` | Enter a path or launch cmd, powershell or code . in the current folder. |
| `Ctrl + Shift + C` | Copy selected paths. |

## Which folder filled the drive?

Sort by Size to bring large folders to the top. The inspector groups files by type and lists the biggest items. A ≥ sign marks a partial total. `F5`

![Storage · Which folder filled the drive?](media/storage.png)

## Keep the destination in sight

Open two folders side by side. Compare sizes and dates or check file contents before moving a project. Pause, resume or cancel a transfer. `F6`

![Split view · Keep the destination in sight](media/dual.png)

**Find duplicates**　Under More tools, find nonempty files with the same size and SHA-256. Double-click a match to reveal it. Review copies before deleting.

## Write on one side, read on the other

Edit a Markdown note in Talvori Studio. Watch headings, lists and quotes take shape as you type. Switch text direction for Persian and English. `Ctrl + S`

![Markdown · Write on one side, read on the other](media/markdown.png)

## Make a quick fix in Studio

Jump to a line, highlight syntax and replace matches across the file. Pick Studio or your default app the first time you open code. Change it later in Settings under Preview. `F11`

![Code · Make a quick fix in Studio](media/code.png)

## Look inside a Jupyter notebook

Edit the JSON of an .ipynb file with a preview of Markdown and code cells beside it. Studio does not run cells or render their outputs. `Ctrl + H`

![Notebooks · Look inside a Jupyter notebook](media/notebook.png)

## Find a moment in a recording

Select an audio file to see its duration. Seek, repeat or adjust playback speed in the inspector. Playback uses Windows media codecs. `Alt + P`

![Audio · Find a moment in a recording](media/player.png)

## Switch from details to thumbnails

Browse up to 1,200 items as tiles. Preview images, PDFs and documents before opening them. Filter a larger folder first. `Ctrl + G`

![Gallery · Switch from details to thumbnails](media/tiles.png)

## Install and update

Run the per-user installer or extract the entire ZIP and open Talvori.exe. Both packages are unsigned. Compare the SHA-256 of your download with the published checksums. HTML previews require the Edge WebView2 Runtime.

```powershell
Get-FileHash .\Talvori-1.5.0-Setup-x64.exe -Algorithm SHA256
```

Settings, pins and up to 60 folder paths with visit counts are stored locally in %LOCALAPPDATA%\OrbitExplorer. Clear folder history from Home. Studio edits text files up to 2 MiB.

## Build and test

On x64 Windows with .NET Framework 4.8 and Windows metadata, run the following in PowerShell 7. Inno Setup 6.5+ is only needed to compile the installer.

```powershell
.\src\build.cmd
.\dist\Talvori.exe
ISCC .\release\setup.iss
```

Run each script from the repository root in a separate PowerShell session on an interactive Windows desktop. Tests create temporary files. The shell test recycles and restores a temporary file.

- [smoke.ps1](tests/smoke.ps1) · Home, Studio, navigation, settings and file watchers. Set TALVORI_FFMPEG to an FFmpeg executable to test silent MP3, M4A and WAV fixtures.
- [page.ps1](tests/page.ps1) · WebView2
- [shell.ps1](tests/shell.ps1) · Recycle Bin and name conflicts
- [transfer.ps1](tests/transfer.ps1) · Copy, pause, resume, cancel and move

## Credits and terms

© Talvori. All rights reserved. Source is public for inspection.

[AvalonEdit 6.3.1.120](src/AvalonEdit-LICENSE.txt) · [WebView2 SDK](src/webview/LICENSE.txt) · [Inno Setup فارسی](https://github.com/jrsoftware/issrc/blob/main/Files/Languages/Unofficial/Farsi.isl)

</div>
