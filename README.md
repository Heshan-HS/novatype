# NovaType v2.0

Lightweight, zero-dependency native Windows Singlish → Sinhala (**Unicode** & **FM Abhaya**) real-time typing utility built by **NovaLab / Novagen**.

## Highlights

- **Ultra-lightweight native Win32/C#** — `NovaType.exe` (~56.5 KB), custom `NovaType-Setup.exe` (~126 KB) with zero external runtime downloads on Windows 10/11 (`.NET Framework 4.0`).
- **System-wide typing** — Works in WhatsApp, Chrome, MS Word, Photoshop, Premiere Pro, VS Code, and any Windows text input using `WH_KEYBOARD_LL` + `SendInput` (`KEYEVENTF_UNICODE` with loop-safe tag `NTYP`).
- **Non-intrusive floating pill** — Layered anti-aliased pill (`WS_EX_LAYERED` + `UpdateLayeredWindow`) with `WS_EX_NOACTIVATE` so it never steals focus, collapsible to a compact `සිං` edge dock tab.
- **Dual output modes** — Seamless switching between **Unicode** (web, WhatsApp, Docs) and **FM Abhaya** (Photoshop, print, legacy DTP).
- **Custom executive installer & clean uninstaller** — Built-in C# setup wizard (`NovaTypeInstaller.cs`) with Desktop shortcut and Run-on-Startup options plus clean uninstall support.

## Global Hotkeys

| Shortcut | Action |
| :--- | :--- |
| `Ctrl + Shift + S` | Toggle Sinhala typing ON / OFF |
| `Ctrl + Shift + U` | Switch output mode (`Unicode` ↔ `FM Abhaya`) |

## Build

Run `build.bat` on Windows (uses the built-in .NET Framework `csc.exe` compiler):

```bat
build.bat
```

Output installer is written to `dist\NovaType-Setup.exe`.

## Repository Structure

- `NovaTypeApp.cs` — Floating layered pill UI, edge dock tab, tray menu, startup toggle
- `KeyboardHook.cs` — Low-level keyboard & mouse hooks (`WH_KEYBOARD_LL` / `WH_MOUSE_LL`) and `SendInput` injection
- `SinglishEngine.cs` — High-accuracy Singlish → Sinhala Unicode & FM Abhaya transliteration engine
- `Typist.cs` — Decides what each key does to the current word (no Windows hooks, so it can be tested)
- `Removal.cs` — Uninstalls NovaType's own files and leaves everything else in the folder
- `Tests/Run-Tests.bat` — Builds and runs the typing and uninstall tests. They press no real keys and use only temporary folders
- `NovaTypeInstaller.cs` — Custom executive installer & uninstaller UI
- `GenAssets.cs` / `novatype.ico` / `wizard_*.bmp` — Icon & installer branding assets
- `NovaType-Setup.iss` — Legacy Inno Setup script (kept for reference)
- `build.bat` — One-click build script
