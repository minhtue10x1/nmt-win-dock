# NmtDock — Ultra-Lightweight Liquid Glass Dock for Windows 11

A tiny, native, macOS/Windows-11-inspired **Liquid Glass** floating dock built in pure C# Win32 / GDI+ / DWM — zero Electron, zero WebView2, zero external dependencies. Compiles to a single **~86 KB** standalone executable using Windows' built-in `csc.exe`, consuming only **~28–30 MB Private RAM** and **~0% idle CPU**.

## Features

### Split 2-Card Liquid Glass Design
- **Center App Dock** — Crystal-clear translucent frosted glass (`ACCENT_ENABLE_BLURBEHIND`) that stays live even while inactive (`WS_EX_NOACTIVATE`), with native Windows 11 antialiased rounded corners and soft shadows.
  - Razor-sharp **48×48 HD shell icons** (`SHIL_EXTRALARGE`).
  - Spacious Windows 11-style icon spacing with a crisp, zero-jitter subtle hover pop.
  - High-contrast **warm amber-gold** active/running indicator bars along the top edge.
  - **Attention Alerts, Unread Badges & Progress Bars**: Event-driven Win32 Shell Hook (`HSHELL_FLASH`) lights up flashing apps (Zalo, Discord, Messenger, Teams…) with an orange-coral glow, displays red unread count badges `(N)`, and renders a green progress bar on active copy/extract/install windows.
- **Right System Info Pill** — Darker frosted glass tint for effortless readability over any wallpaper or bright window, rendered with native **Segoe Fluent Icons** and **Segoe UI Variable**:
  - **Hidden Tray Icons (`^`)**: Opens Windows 11's native Hidden Icons flyout directly above the `^` button **on whichever monitor you clicked**, keeping the hidden default taskbar at 0% opacity (zero flash).
  - **Input Language (`ENG` / `VIE`)**: Live foreground keyboard layout indicator; click to switch (`Win + Space`).
  - **Network & Bluetooth**: Shows live Wi-Fi / Ethernet status and a Bluetooth icon when connected; hovering displays the exact connected **Wi-Fi SSID** and **Bluetooth device name(s)**.
  - **Volume**: Dynamic mute/level icon; scroll mouse wheel to adjust system volume, middle-click to mute/unmute.
  - **Battery**: Crisp battery level + charging glyph + single-line `%` indicator on laptops.
  - **Clock & Date + Glass Calendar**: 2-line Windows 11-style clock (`HH:mm` or `HH:mm:ss`) and full date (`dd/MM/yyyy`); click the clock to open a floating **Winter Frosted Glass Calendar** popup with month navigation (click arrows or scroll wheel) and 1-click jump back to Today.
  - **Notifications & Calendar**: Bell icon to open Windows Notification Center (`Win + N`).
  - **Winter Frosted Glass Control Center**: Click the right pill to open a floating glass Control Center with live **Wi-Fi SSID** and **Bluetooth connected device** cards (click to open Windows Wi-Fi/Bluetooth settings), a macOS-style pill volume slider, Win Quick Settings (`Win + A`), Show Desktop (`Win + D`), Task Manager, Lock PC, Windows Taskbar toggle, Dock Settings, and a **Power bar** (**Sleep**, **Restart**, **Shut down** with confirmation).

### Full Windows Taskbar Replacement
- **Live Window Previews**: Hover over any running app to see real-time GPU-accelerated **DWM Live Thumbnails** (`DwmRegisterThumbnail`) for all open windows, with 1-click focus and close (`×`) buttons.
- **Auto-Import Windows Taskbar Pins**: Automatically copies your existing pinned Windows Taskbar apps on first run, and can re-sync anytime via right-click menu or Settings.
- **Drag-to-Reorder & Drag-to-Pin**: Drag pinned icons left/right directly on the dock to reorder them; drag `.exe` or `.lnk` shortcuts onto the dock to pin.
- **Multi-Monitor Support**: Independent synchronized glass cards on every connected monitor (or Primary Monitor only in Settings), automatically adapting to display changes.
- **Auto-Hide & Smart Fullscreen Pause**: Smooth hover reveal at the bottom edge of any monitor (`14px` default bottom margin), automatically suppressed during true fullscreen games, videos, or presentations (`SHQueryUserNotificationState` + borderless check) while remaining active over normal maximized windows.
- **Safe Windows Taskbar Hiding**: Reclaims the full 48px bottom Desktop WorkArea (`SHAppBarMessage`) so maximized windows fill 100% of the screen with no black gap, keeps the default taskbar permanently invisible while enabled, and automatically restores it on exit, crash, logout, or shutdown.

### Winter Snow Effect
- Gentle falling snowflakes and a calm, natural low snowdrift settled along the bottom glass rim of both cards.
- **0% CPU when hidden**: Snow animation pauses automatically whenever the dock is tucked away, and can be toggled on/off anytime from the right-click menu or Settings.

## Build & Run
No Visual Studio or .NET SDK download required — builds directly with Windows' built-in `.NET Framework 4.x` compiler:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\dist\NmtDock.exe
```

## Emergency Taskbar Restore
If `NmtDock.exe` is ever forcibly terminated (e.g. Task Manager End Task) while **Hide Windows Taskbar** is enabled, run:

```powershell
powershell -ExecutionPolicy Bypass -File .\restore-taskbar.ps1
```

## Configuration
Settings and pinned apps are stored in `%APPDATA%\NmtDock\config.json`.
Right-click either glass card (or the tray icon) → **Dock Settings...** to customize:
- Icon size (`28–56px`), bottom margin (`2–28px`), and auto-hide delay
- Dark Glass / Light Glass theme & Winter Snow Effect
- Multi-monitor mode, fullscreen pause, clock seconds, Hide Windows Taskbar, and Start with Windows
- 1-click **Import Win Pins** sync

## Project Structure
- `src/DockForm.cs` — Centered translucent Liquid Glass app dock, drag-to-reorder, snow effect, and glass tooltip
- `src/SystemTrayForm.cs` — Right-side dark-frosted system info pill (`^`, language, network, volume, battery, clock, notifications)
- `src/WindowPreviewForm.cs` — Live GPU DWM thumbnail previews with click-to-focus and close buttons
- `src/ControlCenterForm.cs` — Floating glass Control Center with macOS pill volume slider and quick actions
- `src/SettingsForm.cs` — Configuration dialog and Windows Taskbar pin importer
- `src/WindowTracker.cs` & `src/IconHelper.cs` — Active window enumeration/grouping and HD 48×48 icon cache
- `src/AudioHelper.cs` — Core Audio COM master volume & mute control
- `src/NativeMethods.cs` — Win32 / DWM / UI Automation / AppBar / Fullscreen interop
- `src/Config.cs` & `src/Program.cs` — JSON config persistence, multi-monitor orchestration, and crash-safe taskbar recovery
- `build.ps1` — Single-command build script (`dist/NmtDock.exe`)
- `restore-taskbar.ps1` — Emergency Windows Taskbar & WorkArea restore script
