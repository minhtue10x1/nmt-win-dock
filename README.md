# NmtDock — Ultra-Lightweight Glass Dock for Windows 11

A tiny, native, macOS/Windows-11-inspired **Liquid Glass** floating dock built in pure C# Win32/GDI+/DWM — zero Electron, zero WebView2, zero external dependencies. Compiles to a single **~85 KB** standalone executable using Windows' built-in `csc.exe`, consuming only **~28–30 MB RAM** and **~0% idle CPU**.

## Features
- **Split 2-Card Translucent Glass Layout**:
  - **Center App Dock**: Floating frosted glass pill with crisp HD (`SHIL_EXTRALARGE`) app icons, subtle zero-jitter hover pop, and active/running indicator pills.
  - **Right System Info Pill**: Full Windows 11 taskbar info using native **Segoe Fluent Icons** & **Segoe UI Variable** — Hidden Tray Icons (`^`), Input Language (`ENG`/`VIE`), Wi-Fi/Ethernet, Volume (scroll-wheel adjust & middle-click mute), Battery + %, 2-line Clock + Date, and Notification Center (`Win+N`).
- **Real GPU Frosted Glass**: Hardware-accelerated Windows 11 DWM Acrylic blur (`SetWindowCompositionAttribute`) with native rounded corners and drop shadows (Dark Glass & Light Glass themes).
- **Live Window Previews**: Hover over running apps to see real-time GPU **DWM Live Thumbnails** (`DwmRegisterThumbnail`) with 1-click focus and close (`×`) buttons.
- **Full Taskbar Workflow**:
  - **Import Windows Taskbar Pins**: Automatically imports apps pinned to your Windows Taskbar on first run (and anytime via Settings or right-click menu).
  - **Drag-to-Reorder** pinned icons directly on the dock, plus drag-and-drop `.exe`/`.lnk` files onto the dock to pin.
  - **Multi-Monitor Support**: Independent synchronized glass cards on every connected monitor; clicking `^` opens the Windows Hidden Tray Icons flyout right on the monitor you clicked.
  - **Smart Fullscreen Pause**: Automatically suppresses bottom-edge hover reveal during fullscreen games or videos.
  - **Safe Windows Taskbar Hiding**: Reclaims the full 48px bottom Desktop WorkArea (`SHAppBarMessage`) so maximized windows fill 100% of the screen, and automatically restores the Windows taskbar on exit, crash, or shutdown (plus an emergency `restore-taskbar.ps1` helper).
- **Winter Snow Effect**: Optional gentle falling snow particles and puffy snowdrifts resting on the top glass rim (pauses completely at 0% CPU when hidden).

## Build & Run
No Visual Studio or .NET SDK download required — uses Windows' built-in `.NET Framework 4.x` compiler:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\dist\NmtDock.exe
```

## Emergency Taskbar Restore
If you ever kill `NmtDock.exe` forcibly while **Hide Windows Taskbar** is enabled, run:

```powershell
powershell -ExecutionPolicy Bypass -File .\restore-taskbar.ps1
```

## Configuration
Settings and pinned apps are stored in `%APPDATA%\NmtDock\config.json`.
Right-click either glass card (or the tray icon) → **Dock Settings...** to customize icon size, bottom margin, auto-hide delay, theme, snow effect, multi-monitor mode, and Windows startup.
