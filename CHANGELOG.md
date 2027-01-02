# Changelog

All notable changes to MD102 Control. Newest first.

## [2.3.2] - 2027-01-02 - Safer imports and planted files

Security update. Importing a settings file now shows which programs it would open, and files placed next to the exe can no longer get into the app.

### Security

- **Import** lists every program, file and website that buttons and gestures in the file would open, before anything is replaced.
- A file named like a Windows library and placed next to the exe is no longer loaded into the app.
- Settings and stats that versions before 2.3.1 left next to the exe are taken over once. After that, a settings file that turns up there is ignored.
- Settings files cannot refer to other files or addresses.
- GitHub signs a record of each build, so a download can be checked. See `SECURITY.md`.

### Files

- `src/Guard.cs` (new)
- `src/Settings.cs`
- `src/Stats.cs`
- `src/Program.cs`
- `src/UI/Pages.cs`
- `tests/storage.ps1`
- `SECURITY.md` (new)
- `.github/workflows/*.yml`

## [2.3.1] - 2027-01-01 - No files left next to the exe

Settings and stats are now saved only in `%APPDATA%\MD102Control`, so an exe on the desktop no longer leaves files there. Your current settings and stats are kept.

### Changed

- `MD102Control.settings.xml` and `MD102Control.stats.xml` are written only to `%APPDATA%\MD102Control`. Before, they went next to the exe with a copy in `%APPDATA%`.
- Files that older versions left next to the exe are read if they are newer, and never written or deleted. After 2.3.1 has started once they can be deleted by hand.
- The write test next to the exe (`.md102control_write_test`) is gone.
- Running from a USB stick: settings no longer travel with the exe. Use Export and Import.

### Fixed

- The app closes when the updater Shelf asks it to (event `Local\MD102Control.Exit`), so one-click updates restart it.
- `MD102Control.exe.shelf-old`, the old version left behind by an update, is deleted at startup.

### Files

- `src/Settings.cs`
- `src/Stats.cs`
- `src/Program.cs`
- `src/TrayApp.cs`
- `src/UI/Pages.cs`
- `tests/storage.ps1` (new)
- `.github/workflows/*.yml`

## [2.3.0] - 2026-12-04 - Traced MD102 drawing, .NET Framework 4.8 targeting, per-monitor DPI

Toolchain and platform update. The exe still runs on the .NET Framework built into Windows 10/11 with nothing to install, now with 4.8 runtime behaviour, per-monitor DPI and leaner startup.

### Changed

- Buttons and Gestures test pads draw the MD102 from its product line drawing: traced body outline, both grip lines, the split top strip, a dotted rubber wheel (tiled `DrawingBrush`) and the two slanted thumb buttons. Geometries are parsed once and frozen; the click areas follow the grip lines down to the end of the wheel.
- App page hero image uses the same traced drawing.
- New `src/AssemblyInfo.cs` with `[assembly: TargetFramework(".NETFramework,Version=v4.8")]`. Without it a csc-built exe ran with the .NET 4.0 AppContext quirks; WPF and WinForms now use the 4.8 defaults, including per-monitor DPI scaling (`WM_DPICHANGED`) and the accessibility and rendering fixes since 4.6.2.
- Assembly metadata: `AssemblyVersion`/`AssemblyFileVersion` 2.3.0.0, title, product and copyright, so Explorer's Properties > Details shows the version.
- `app.manifest`: `dpiAwareness` `PerMonitorV2, PerMonitor` (was system-aware `dpiAware true`), so the window is sharp on mixed-DPI setups instead of bitmap-stretched on the second monitor.
- `app.manifest`: Common Controls 6 dependency (themed tray menu and dialogs), `longPathAware`, and `heapType` `SegmentHeap` for a smaller native heap on Windows 10 2004+ and Windows 11.
- `build.bat`: `/debug-` (no PDB) and `/highentropyva+` (64-bit ASLR).
- CI: `actions/checkout@v7` and `actions/upload-artifact@v7` (Node.js 24 runtime).

### Performance

- The show/exit listener thread is replaced by two `ThreadPool.RegisterWaitForSingleObject` waits: one less thread and its 1 MB stack reservation for the life of the app.
- `[assembly: NeutralResourcesLanguage("en")]` stops the resource manager probing for satellite assemblies at startup.
- `StatsCollector.Click` no longer calls `DateTime.Now` (a time-zone conversion) per click; the local hour is cached with the 10 s day check.

### Removed

- Unused `Native.SendMessage` P/Invoke and `Ui.IcoApps` icon path (left over from the per-app profile UI removed in 2.1.0).
- `.github/workflows/publish-all.yml`, the one-time workflow that published releases 1.0.0 to 2.2.0.

### Files

- `src/AssemblyInfo.cs` (new)
- `assets/app.manifest`
- `build.bat`
- `src/TrayApp.cs`
- `src/Stats.cs`
- `src/Native.cs`
- `src/UI/Ui.cs`
- `.github/workflows/*.yml`
- `src/UI/TestPads.cs`
- `docs/index.html`

## [2.2.0] - 2026-11-29 - Office sideways scrolling via SmallScroll; lean engine

Sideways scrolling in Excel, Word and PowerPoint confirmed working. Per-app profile code removed and the hot paths made allocation-free. 6,385 lines of C# + 365 lines of XAML.

### Fixed

- Sideways scrolling in Office: `EXCEL`, `WINWORD` and `POWERPNT` now receive `ActiveWindow.SmallScroll(Down, Up, ToRight, ToLeft)` through late-bound IDispatch (`Marshal.GetActiveObject("Excel.Application" | "Word.Application" | "PowerPoint.Application")` + `Type.InvokeMember`). Excel: 2 columns per notch, Word/PowerPoint: 3 steps. The RCW is cached and released on any COM failure (cell edit mode, Office closed, elevated Office), then `WM_HSCROLL` is used as fallback.

### Added

- `InputSender.LastSideways` diagnostic (process name, window class via `GetClassName`, method used, direction), shown on the Scrolling page and refreshed every 2 s.

### Performance

- `LowLevelMouseProc` takes `ref MSLLHOOKSTRUCT` and `CallNextHookEx` has a matching `ref` overload: no `Marshal.PtrToStructure` boxing for each of the hundreds of mouse events per second.
- Foreground changes no longer call `SystemParametersInfo`; `EVENT_SYSTEM_FOREGROUND` only updates `MouseEngine.CurrentApp` for the per-app click stat.
- Window `DispatcherTimer`s (test-area 150 ms, refresh 2 s) start and stop with `IsVisibleChanged` instead of running for the life of the window.
- The WPF window is closed and released (`GC.Collect()`) after 2 minutes hidden in the tray; recreated on demand.
- Playground redraw skipped when a signature of all displayed values is unchanged.
- Stats file written only when `StatsCollector.TakeDirty()` reports a change (was every 60 s unconditionally).
- Battery scan enumerates the `BTHLE` device tree first; the full `DIGCF_ALLCLASSES` walk is only a fallback.

### Removed

- Profile picker, App profiles page, copy-to-all banner, `Profile.MatchesApp`, `AppSettings.UseAppProfiles`, `MainWindow.Prompt`, running-app menu, tray "Profile" item, `Ui.Stack`.

### Files

- `src/InputSender.cs`
- `src/MouseEngine.cs`
- `src/Native.cs`
- `src/Stats.cs`
- `src/Battery.cs`
- `src/TrayApp.cs`
- `src/Settings.cs`
- `src/UI/MainWindow.cs`
- `src/UI/Pages.cs`
- `src/UI/Playground.cs`
- `src/UI/Ui.cs`

## [2.1.0] - 2026-11-29 - One settings set for every app

Per-app profile switching disabled: the engine always uses the Default profile.

### Breaking

- `TrayApp.UpdateActiveProfile()` always resolves to `Settings.Profiles[0]`; app profiles are no longer matched against the foreground process.

### Changed

- `Profile.PassThrough` is forced to `false` on the active set (a per-app concept).

### Upgrade

- Existing app profiles stay in `MD102Control.settings.xml` untouched (ignored). Anything configured only in an app profile must be set again under Default.

### Files

- `src/TrayApp.cs`
- `src/UI/MainWindow.cs`
- `src/UI/Pages.cs`
- `src/UI/Playground.cs`
- `src/Settings.cs`

## [2.0.3] - 2026-11-29 - Global sideways switches; Shift released during HWHEEL injection

Sideways scrolling moved from per-profile to global settings.

### Changed

- New `AppSettings.SidewaysWithShift` and `AppSettings.ReverseSideways`, pushed to `MouseEngine.ShiftSideways` / `ReverseSideways` (volatile). One-time migration guarded by `AppSettings.SidewaysMigrated`: enabled if any profile had `ShiftHorizontal` / `ReverseHorizontal`.

### Fixed

- With Shift physically held, injected `MOUSEEVENTF_HWHEEL` reached apps as Shift + horizontal wheel. `SidewaysWheel()` now sends `KEYUP VK_LSHIFT/VK_RSHIFT`, the HWHEEL notches and `KEYDOWN` again in a single `SendInput` batch, only for the Shift keys `GetAsyncKeyState` reports down.

### Files

- `src/InputSender.cs`
- `src/MouseEngine.cs`
- `src/Settings.cs`
- `src/TrayApp.cs`
- `src/UI/Pages.cs`
- `src/UI/Playground.cs`

## [2.0.2] - 2026-11-29 - Delta-proportional WPF scrolling; WM_HSCROLL path; MD102 drawing

Three fixes after the first 2.0 build ran.

### Fixed

- WPF `ScrollViewer` scrolls one fixed step per `MouseWheel` event regardless of `Delta`, so smooth scrolling (about 7 sub-notch events per notch) scrolled about 7x. A window-level `PreviewMouseWheel` handler now scrolls the nearest scrollable `ScrollViewer` by `Delta / 120 x WheelScrollLines x 16 px` (one viewport when `WheelScrollLines == -1`).
- Office ignored `WM_MOUSEHWHEEL`. `InputSender.Sideways()` posts `WM_HSCROLL` (`SB_LINELEFT` / `SB_LINERIGHT`) to the `WindowFromPoint` target for processes in `AppSettings.ClassicSidewaysApps`, accumulating partial deltas to whole notches. (Superseded for Office by `SmallScroll` in 2.2.0.)

### Added

- `AppSettings.ClassicSidewaysApps` (default `EXCEL, WINWORD, POWERPNT, OUTLOOK, ONENOTE, MSACCESS, VISIO`). `ScrollLeft` / `ScrollRight` actions and auto-scroll route through `Sideways()`.

### Changed

- Buttons/Gestures test pad redrawn as a right-handed ergonomic body with wheel ring and labelled side buttons.

### Files

- `src/InputSender.cs`
- `src/MouseEngine.cs`
- `src/Native.cs`
- `src/Settings.cs`
- `src/UI/MainWindow.cs`
- `src/UI/TestPads.cs`

## [2.0.1] - 2026-11-29 - Reverse sideways direction

Per-profile switch to flip horizontal scrolling.

### Added

- `Profile.ReverseHorizontal`. Native `WM_MOUSEHWHEEL` events (touchpads, tilt wheels) are swallowed and re-emitted negated when set.

### Changed

- For Shift + wheel the sideways sign is now taken from the physical delta, no longer from the `ReverseScroll`-adjusted one.

### Files

- `src/MouseEngine.cs`
- `src/Native.cs`
- `src/Settings.cs`
- `src/UI/Pages.cs`
- `src/UI/Playground.cs`

## [2.0.0] - 2026-11-29 - WPF rewrite: Playground, local stats, test mode

The UI moved from WinForms to WPF (built in code, no XAML compiler). Still compiled by the .NET Framework 4.8 `csc.exe`.

### Breaking

- Message loop is now `System.Windows.Application.Run()` (`ShutdownMode.OnExplicitShutdown`) with `DispatcherSynchronizationContext`; WinForms is only used for `NotifyIcon`. `src/MainForm.cs` removed.
- Build needs WPF references: `/lib:%FW%\WPF`, `PresentationFramework`, `PresentationCore`, `WindowsBase`, `System.Xaml`; sources read as UTF-8 via `/codepage:65001`.

### Added

- Theme: `ui/Theme.xaml` ResourceDictionary embedded with `/resource:...,MD102Control.Theme.xaml` and loaded by `XamlReader.Load`; on failure the app runs unstyled and logs to `%TEMP%\MD102Control-error.log`.
- Stats: `StatsCollector` fed from the hook thread under one lock; `MD102Control.stats.xml` (31 days kept, top-N lists capped at 200 names, mirrored to `%APPDATA%`). Pointer travel in metres from `GetDeviceCaps(HORZSIZE) / HORZRES`. Battery days-left: least-squares slope over daily readings since the last jump of 15+ points.
- Test mode: `MouseEngine.SetTestArea(hwnd, rect)`; `InTest()` = pointer inside rect and `GetAncestor(WindowFromPoint(pt), GA_ROOT) == hwnd`. Actions raise `TestAction` / `TestScroll` instead of `SendInput`; a kept side-button press also swallows its release.
- Playground: 2100 x 1150 `Canvas` in a `ScrollViewer` with `ScaleTransform` layout zoom 0.5-1.6, drag-to-pan, draggable cards persisted to `AppSettings.Cards`.
- Dark title bar via `DwmSetWindowAttribute(20 / 19)`; `WM_MOUSEHWHEEL` handled through an `HwndSource` hook (WPF has no horizontal wheel event).

### Changed

- `build.bat` deletes leftover `src\MainForm.cs` (avoids CS0101) and polls for the old process 6 x 2 s.

### Files

- `src/UI/*.cs (new)`
- `ui/Theme.xaml (new)`
- `src/Stats.cs (new)`
- `src/TrayApp.cs`
- `src/Program.cs`
- `src/MouseEngine.cs`
- `build.bat`

## [1.3.0] - 2026-11-29 - Scroll multiplier, acceleration, auto-scroll, precision, long-press, debounce

Eight features from common requests for X-Mouse Button Control, Logitech Options+ and Mac Mouse Fix.

### Added

- `ActionType` values `ScrollLeft`, `ScrollRight` (`MOUSEEVENTF_HWHEEL`), `AutoScroll`, `PrecisionHold`, `PrecisionToggle`.
- `Profile.ScrollSpeedPercent` (25-1000) multiplies each delta. `ScrollAcceleration`: streak grows on inter-notch gaps under 60 ms, resets over 150 ms or on direction change; factor `min(1 + 1.5 x strength, 1 + 0.15 x strength x streak)`.
- Shift + wheel to `MOUSEEVENTF_HWHEEL`, detected with `GetAsyncKeyState(VK_SHIFT)` inside the hook.
- Auto-scroll: 15 ms timer, 12 px dead zone, 0.4 wheel units per px per tick; any button-down ends it and is swallowed together with its matching up (`msg + 1`).
- Precision mode overrides `SPI_SETMOUSESPEED` with `AppSettings.PrecisionSpeed` while active.
- Long-press: `MSLLHOOKSTRUCT.time` difference of at least `LongPressMs` (default 500) between down and up.
- Debounce: a second `WM_LBUTTONDOWN` / `WM_RBUTTONDOWN` within `DebounceMs` of the previous up is swallowed with its up.

### Changed

- `WheelBurst()` re-emits totals as 120-unit notches plus remainder, so apps that ignore delta magnitude still travel the right distance.

### Files

- `src/MouseEngine.cs`
- `src/InputSender.cs`
- `src/Settings.cs`
- `src/TrayApp.cs`
- `src/MainForm.cs`

## [1.2.1] - 2026-11-29 - --exit command; build.bat closes the running copy

Fixes CS0016 (output file locked) during rebuilds.

### Added

- `MD102Control.exe --exit`: sets named event `MD102Control_Exit_v1`; the running instance waits on it with `WaitHandle.WaitAny` and calls `ExitApp()` (settings saved, SPI state restored).

### Changed

- `build.bat` checks `tasklist`, runs `--exit`, waits, then prompts.

### Files

- `src/Program.cs`
- `src/TrayApp.cs`
- `build.bat`

## [1.2.0] - 2026-11-29 - XBUTTON1 / XBUTTON2 support

The MD102 has Back and Forward side buttons, which earlier versions missed.

### Added

- `WM_XBUTTONDOWN` / `WM_XBUTTONUP` handling (`HIWORD(mouseData)`: 1 = Back, 2 = Forward). Unmapped buttons are passed straight to `CallNextHookEx`.
- Profile fields `BackButton`, `ForwardButton`, `BackHoldScroll`, `ForwardHoldScroll` and their up/down bindings.

### Files

- `src/MouseEngine.cs`
- `src/Native.cs`
- `src/Settings.cs`
- `src/MainForm.cs`

## [1.1.0] - 2026-11-29 - Settings carry-over and import/export

Updating no longer loses settings.

### Added

- Every save also writes `%APPDATA%\MD102Control\MD102Control.settings.xml`; a new exe without a local file loads it and sets `SettingsStore.CarriedOver` (tray notice).
- Export / Import (`SettingsStore.WriteFile` / `ReadFile`); import copies public fields into the live `AppSettings` by reflection so the engine keeps its reference.

### Upgrade

- From 1.0.x copy `MD102Control.settings.xml` from the old `dist` folder once.

### Files

- `src/Settings.cs`
- `src/TrayApp.cs`
- `src/MainForm.cs`

## [1.0.1] - 2026-11-29 - Persist wheel lines; commit typed numbers

null

### Fixed

- `SPI_SETWHEELSCROLLLINES` now uses `SPIF_UPDATEINIFILE | SPIF_SENDCHANGE`: Chromium and WinUI read `HKCU\Control Panel\Desktop\WheelScrollLines`, so a session-only change was ignored. The original value is still restored on exit.
- `NumericUpDown` commits on `KeyUp` by reading `.Value` (forces `ValidateEditText`).

### Files

- `src/WindowsMouse.cs`
- `src/Native.cs`
- `src/MainForm.cs`

## [1.0.0] - 2026-11-29 - Initial release

Portable tray app, C# 5 + WinForms, compiled with the `csc.exe` that ships with Windows.

### Added

- `WH_MOUSE_LL` hook on a dedicated thread with its own `GetMessage` loop; events flagged `LLMHF_INJECTED` are ignored to avoid feedback loops. Output through `SendInput`, tagged with `dwExtraInfo = 0x4D443130`.
- Pointer: `SPI_SETMOUSESPEED` (1-20) and `SPI_SETMOUSE` acceleration triple `{6,10,1}` / `{0,0,0}`. Writes use `SPIF_SENDCHANGE` only; the state is snapshotted on start and restored on exit.
- Scrolling: lines per notch (`-1` = `WHEEL_PAGESCROLL`), reverse by negating `HIWORD(mouseData)`, smooth scrolling as ease-out re-emission on a 10 ms timer that preserves the total delta.
- 40 `ActionType`s; `Shortcut.Parse` maps text to VK codes and sets `KEYEVENTF_EXTENDEDKEY` for navigation and media keys; Lock uses `LockWorkStation`.
- Gestures from the `WM_MBUTTONDOWN` to `WM_MBUTTONUP` displacement (default 60 px); hold-to-scroll on wheel and right button, with right-drag handed back after 10 px.
- Per-app profiles via `SetWinEventHook(EVENT_SYSTEM_FOREGROUND)`; Store apps resolved through `ApplicationFrameHost` child windows.
- Battery: `SetupDiGetDevicePropertyW` with `DEVPKEY_Bluetooth_Battery` `{104EA319-6EE2-4701-BD47-8DDBF425BBE5},2`, polled every 5 min off the UI thread.
- Settings via `XmlSerializer` next to the exe (fallback `%APPDATA%`); `.github/workflows/build.yml` builds on `windows-latest`.

### Files

- `src/*.cs`
- `build.bat`
- `assets/app.manifest`
- `assets/app.ico`
