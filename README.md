# TRUST YOUR TECHNOLUST Screensaver (Windows 11)

A customizable Windows screensaver built with .NET 8 WinForms that renders:

TRUST YOUR TECHNOLUST

Users can customize:
- Font family, size, and style
- Text color
- Background color
- Animation style (18 options)
- Animation speed
- UI language (English, Swedish, German, French, Spanish)

Settings are saved to:
%LOCALAPPDATA%\TytScreensaver\settings.json

---

## 1. Development Environment Setup

1. Install Visual Studio 2022 (or later) with the .NET desktop development workload, or install the standalone .NET 8 SDK.
2. Open this folder in VS Code or Visual Studio.
3. Build from terminal:

```powershell
dotnet build .\TytScreensaver\TytScreensaver.csproj -c Release
```

---

## 2. One-Step Install (Recommended)

Run the installer script from the workspace root. It self-elevates to Administrator, publishes a single-file self-contained build, renames it to .scr, and copies it to System32.

```powershell
.\Install-TytScreensaver.ps1
```

Installer behavior:
1. Publishes for win-x64 with self-contained runtime.
2. Creates TytScreensaver.scr.
3. Installs to %WINDIR%\System32\TytScreensaver.scr.
4. Optionally opens Screen Saver Settings using:

```powershell
control.exe desk.cpl,,1
```

To uninstall:

```powershell
Remove-Item "$env:WINDIR\System32\TytScreensaver.scr" -Force
```

---

## 3. Manual Build and Install

Publish the app:

```powershell
dotnet publish .\TytScreensaver\TytScreensaver.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true --output .\publish
```

Rename and install:

```powershell
Copy-Item .\publish\TytScreensaver.exe .\TytScreensaver.scr
Copy-Item .\TytScreensaver.scr "$env:WINDIR\System32\TytScreensaver.scr"
```

---

## 4. Run Modes (Standard Screensaver Arguments)

| Argument | Action |
|---|---|
| (none) or /c | Open configuration UI |
| /s | Run screensaver fullscreen |
| /p <HWND> | Run preview mode inside Windows Screen Saver Settings |

Examples:

```powershell
dotnet run --project .\TytScreensaver\TytScreensaver.csproj -- /c
dotnet run --project .\TytScreensaver\TytScreensaver.csproj -- /s
```

---

## 5. Settings UI and Preview

The settings window is intentionally large to support big fonts and long text preview.

- Window size: 980x740
- Large preview panel for better readability
- Adaptive preview font fitting so TRUST YOUR TECHNOLUST remains fully visible in preview
- Preview fitting only affects the settings preview panel, not the saved runtime font choice

Controls:

| Control | Purpose |
|---|---|
| Font | Pick font family, size, and style |
| Text Color | Choose text foreground color |
| Background | Choose background color |
| Animation | Select one of 18 animation styles |
| Speed | Set animation speed from 1 to 20 |
| Language | Switch UI labels among 5 languages |
| Preview | Run fullscreen test with current settings |
| Save | Persist settings |

---

## 6. Animation Styles (18 Total)

| Style | Description |
|---|---|
| Bounce | Classic bounce motion across the screen |
| Marquee | Horizontal scroll with sine-wave vertical drift |
| Orbit | Circular orbit around the screen center |
| FadePulse | Centered text with pulsing opacity |
| Spiral | Expanding and contracting spiral path |
| MatrixDrift | Falling random characters behind centered main text |
| ParticleFall | Falling dot particles with moving text overlay |
| Typewriter | Characters reveal one by one with cursor |
| Wave | Per-character vertical wave effect |
| Glitch | Intermittent RGB offset glitch bursts |
| Zoom | Smooth zoom in and out |
| Pendulum | Pendulum swing motion with arm line |
| Rainbow | Continuous hue cycling |
| Starfield | 3D starfield projection plus centered text |
| Neon | Glow passes around sharp foreground text |
| Pinball | Multiple bouncing text instances |
| Vortex | Orbit plus self-rotation |
| TerminalHack | Simulated coding terminal sequence ending in blinking TRUST YOUR TECHNOLUST |

---

## 7. Performance Notes

- Rendering uses double buffering in WinForms.
- Particle and star effects use pooled struct arrays to avoid per-frame heap allocations.
- Default timer interval is 16 ms (about 60 FPS).
- If needed for lower CPU usage on slower systems, increase timer interval in ScreensaverForm.

---

## 8. Testing Checklist (Windows 11)

1. All 18 animations run correctly.
2. TerminalHack runs full cycle: typing, pause, blinking result, restart.
3. Large fonts are fully visible in settings preview.
4. Screensaver exits on keyboard input, mouse click, or mouse move.
5. Multi-monitor fullscreen opens one form per display.
6. /p <HWND> preview works in Windows screen saver dialog.
7. Installer copies .scr to System32 and opens settings dialog successfully.
8. Settings persist across application restarts.

---

## Project Structure

| Path | Purpose |
|---|---|
| TytScreensaver/Program.cs | Argument parsing and mode routing |
| TytScreensaver/Forms/ConfigForm.cs | Branded settings UI with localization and adaptive preview fit |
| TytScreensaver/Forms/ScreensaverForm.cs | Animation engine and screensaver runtime |
| TytScreensaver/Services/SettingsService.cs | JSON persistence in LocalAppData |
| TytScreensaver/Services/LocalizationService.cs | UI strings for 5 languages |
| TytScreensaver/Models/ScreensaverSettings.cs | Settings model and enums |
| TytScreensaver/ScreensaverApplicationContext.cs | Multi-monitor screensaver lifecycle |
| Install-TytScreensaver.ps1 | Self-elevating installer and publisher |

