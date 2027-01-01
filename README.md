# MD102 Control

A free, open-source, **portable** companion app for the **ASUS Wireless Mouse MD102** on **Windows 11** (also works on Windows 10).

ASUS doesn't make configuration software for the MD102. This app adds the things you'd expect from a mouse app: button remapping, gestures, smooth or reversed scrolling, and a battery display.

**Version 2** has a new Material 3 style dark interface:

- **Playground home page:** a big canvas you pan around (drag empty space), zoom (Ctrl + wheel) and rearrange (drag cards). It shows live stats: battery and days left, clicks per button, switch life used (of the rated 10 million clicks), scrolling, pointer travel, clicks by hour, most-used actions, the apps you click most, blocked double-clicks, gestures, battery history and quick switches.
- **Test pads:** the Pointer, Scrolling, Buttons and Gestures pages have a test pad. Inside it, every button, long press, gesture and hold-and-scroll is *shown*, never run, so you can safely try settings (Back won't navigate, macros won't fire). Scrolling settings apply live there.

> Not made by, endorsed by or affiliated with ASUS.

## Features

| Area | What you can do |
|---|---|
| **Pointer** | Pointer speed (1–20), turn "Enhance pointer precision" (acceleration) on or off |
| **Scrolling** | Lines per notch or one screen at a time, reverse ("natural") scrolling, smooth scrolling with adjustable glide, **scroll speed** (25–1000%), **scroll acceleration** (spin fast to go further), **Shift + wheel scrolls sideways in every app** (Excel, Word and PowerPoint via Office's own scroll command), with an optional **reverse sideways direction** |
| **Auto-scroll** | Set any button to *Auto-scroll*: move the mouse up/down/left/right to scroll hands-free, any click stops it. Works in every app, not just browsers |
| **Precision mode** | "Sniper" mode: hold a button (or toggle) to slow the pointer for fine work |
| **Long press** | Each side button and the wheel button can do a different action when held for a moment (time adjustable) |
| **Double-click fix** | Ignores the phantom second click from a worn switch (adjustable 10–250 ms) |
| **Side buttons** | Remap Back and Forward to any action (or leave them as Back/Forward). Hold a side button and scroll for extra actions (defaults: Back + scroll = zoom, Forward + scroll = previous/next track) |
| **Wheel button** | Remap the wheel click to ~40 actions: Back, Forward, Copy/Paste, close/reopen tab, Task View, virtual desktops, media keys, volume, screenshot, lock, any custom shortcut, or open any program, file or website |
| **Hold + scroll** | Hold the wheel button and scroll (default: volume up/down). Hold the right button and scroll (default: previous/next tab). Normal right-click and right-drag keep working |
| **Gestures** | Hold the wheel button, move up/down/left/right, release → an action for each direction |
| **Battery** | Shows the MD102 battery % (over Bluetooth) in the window and the tray, and warns you when it's low |
| **General** | Swap left/right buttons, double-click speed (with a test box), ClickLock, show the pointer when you press Ctrl, start with Windows |
| **DPI** | Explains the on-mouse DPI combo and the light colors (see below) |

### Where the ideas came from

Features were picked from what people repeatedly ask for on Reddit and in support forums for mouse tools (X-Mouse Button Control, Logitech Options+, Mac Mouse Fix) and apps that lack them: per-app scroll speed (Acrobat's slow scrolling), Shift+wheel sideways scrolling, universal middle-click auto-scroll, a software fix for double-clicking switches, timed/long-press button actions, sniper mode, and keeping settings across updates.

### What it *can't* do (and why)

- **Change DPI from the PC.** The MD102 stores DPI (800 / 1000 / 1600) inside the mouse, and ASUS hasn't published a way for software to change it. Change it on the mouse: **hold the left button and the wheel together for 3 seconds**. Use the Pointer speed slider for finer control.
- **Battery over the USB dongle.** Battery level only comes through Bluetooth.
- **Only affect the MD102.** Windows doesn't tell apps which mouse produced an event, so settings apply to every mouse or touchpad on the PC.
- **Control admin windows** unless you run MD102 Control as administrator. Windows blocks normal apps from sending input to elevated windows.

## Get the .exe

### Option A: Download it (easiest)

Grab **[MD102Control.exe](https://github.com/anuranborah99-ui/md102_control/releases/latest/download/MD102Control.exe)** from the [latest release](https://github.com/anuranborah99-ui/md102_control/releases/latest). It's a single portable file: put it anywhere and run it. Each release also has a zip and a SHA-256 checksum, built by GitHub Actions straight from the tagged source.

App page: **https://anuranborah99-ui.github.io/md102_control/**

### Option B: Build it yourself (one double-click, nothing to install)

Windows 10/11 already includes the C# compiler this project needs (.NET Framework 4.8).

1. Download or clone this repository.
2. Double-click **`build.bat`**.
3. Your app is at **`dist\MD102Control.exe`**. Copy it anywhere you like (Desktop, a tools folder, a USB stick).

### How releases are built

`.github/workflows/build.yml` builds the exe on every push (download it from **Actions** → run → **Artifacts**). To publish a version, write `notes/vX.Y.Z.md`, bump `Version` in `src/TrayApp.cs` and `src/AssemblyInfo.cs`, and add it to `notes/releases.json`, `docs/releases.html` and `CHANGELOG.md`. Merging that to `main` publishes the version by itself: `.github/workflows/release.yml` tests the exe, creates the release and attaches `MD102Control.exe`, `MD102Control-vX.Y.Z.zip` and `MD102Control.exe.sha256` to that release. See [CHANGELOG.md](CHANGELOG.md) for every version.

> Windows SmartScreen may warn about an unsigned app the first time. Click **More info → Run anyway**. That's normal for a self-built exe.

## Use it

1. Pair the mouse over Bluetooth: slide the switch underneath to **Bluetooth**, hold the pairing button for 3+ seconds (blue light flashes fast), then add it in **Settings → Bluetooth & devices**.
2. Run `MD102Control.exe`. The settings window opens and an icon appears in the tray near the clock.
3. Change anything. It applies immediately and saves automatically.
4. Close the window: the app keeps running in the tray. Right-click the tray icon → **Exit** to quit.


**Custom shortcuts:** choose *Custom keyboard shortcut…* and type keys joined with `+`, e.g. `Ctrl+Shift+Esc`, `Win+Alt+R`, `Ctrl+F5`, `Alt+PrtSc`.

**Open program:** choose *Open program, file or website…* and type `notepad`, `"C:\Path With Spaces\app.exe" --arg`, a folder path, or `https://…`.

## Updating

Your settings and stats carry over automatically: they're in `%APPDATA%\MD102Control`, so it doesn't matter where the exe is. Versions up to 2.3.0 also saved them next to the exe. 2.3.1 and later read those old files if they are newer, and never write there. Once 2.3.1 has started, you can delete `MD102Control.settings.xml` and `MD102Control.stats.xml` next to the exe.

So, to update:

1. Right-click the tray icon → **Exit**.
2. Build or download the new `MD102Control.exe`, in the same folder or a new one.
3. Run it.

To move settings to another PC, use **About → Export settings…** and **Import settings…**. New settings added in later versions start at their defaults; everything you already set is kept.

## Portable: what it touches

- **Settings:** `MD102Control.settings.xml` in `%APPDATA%\MD102Control`. Nothing is written next to the exe. Moving to another PC or running from a USB stick? Use Export and Import.
- **Windows mouse settings:** changed only for the current sign-in and put back when you exit (you can turn that off on the General tab). The one exception is *lines per wheel notch*: it's saved the same way the Windows Settings app saves it, because Chrome, Edge and Windows 11 apps ignore it otherwise. It's still put back to your original value when you exit.
- **Registry:** only if you tick *Start with Windows* (one value under `HKCU\…\Run`). If you move the exe, the entry follows it the next time the app runs.
- **Stats:** `MD102Control.stats.xml` in the same folder (counts only: clicks per button, notches, distance, actions, app names, daily battery %). Turn off or reset on the General page.
- **Errors:** logged to `%TEMP%\MD102Control-error.log`.

To remove it: untick *Start with Windows*, exit, delete the exe, and delete the `%APPDATA%\MD102Control` folder.

## The mouse's light

| Light | Meaning |
|---|---|
| Blue, flashing fast | Bluetooth pairing mode |
| Blue, steady | Bluetooth connected |
| Red, flashing | Battery below 20% |
| White, 1 / 2 / 3 blinks | DPI set to 800 / 1000 / 1600 |

## How it works (for contributors)

Plain C# 5 + WPF (window) and WinForms (tray icon) on .NET Framework 4.8, so it compiles with the `csc.exe` built into Windows. No NuGet, no SDK, no XAML compiler.

| File | Job |
|---|---|
| `src/UI/*.cs`, `ui/Theme.xaml` | WPF interface built in code; the Material 3 theme is a XAML resource embedded in the exe and loaded at startup |
| `src/Stats.cs` | Local usage counts for the Playground (no positions, no keystrokes) |
| `src/MouseEngine.cs` | Low-level mouse hook (`WH_MOUSE_LL`) on its own thread: wheel-button remap, gestures, hold-and-scroll, reverse/smooth scroll |
| `src/InputSender.cs` | Turns actions into `SendInput` keyboard/mouse events; parses custom shortcuts |
| `src/WindowsMouse.cs` | `SystemParametersInfo` get/set (speed, acceleration, scroll lines, swap, double-click, ClickLock, Ctrl-locate), snapshot/restore, start-with-Windows |
| `src/Battery.cs` | Reads the Bluetooth battery level Windows stores on the device (`DEVPKEY_Bluetooth_Battery`) via SetupAPI |
| `src/ForegroundWatcher.cs` | Watches which app is in front (`SetWinEventHook`), for the "where you click most" stat |
| `src/Settings.cs` | Settings model (XML) and where it is saved |
| `src/MainForm.cs` | The settings window, built in code |
| `src/TrayApp.cs` | Tray icon, applying settings, battery polling, glue |

Ideas welcome: a DPI protocol (if anyone reverse-engineers the MD102's HID reports), per-device filtering via Raw Input, more gesture directions.

## License

MIT. See [LICENSE](LICENSE).
