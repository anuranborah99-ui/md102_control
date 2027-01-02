<p><img src="docs/images/hero.webp" width="100%" alt="MD102 Control, with battery level and click counts on the home page"></p>

<p align="center">
  <a href="../../releases/latest"><img src="https://img.shields.io/github/v/release/anuranborah99-ui/md102_control?style=flat-square&label=version&color=7c5cdb" alt="Latest version"></a>
  <img src="https://img.shields.io/badge/Windows-10_and_11-30363d?style=flat-square" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/mouse-ASUS_MD102-30363d?style=flat-square" alt="ASUS MD102">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licence-MIT-30363d?style=flat-square" alt="MIT licence"></a>
</p>

<p align="center">
  <b><a href="../../releases/latest/download/MD102Control.exe">Download for Windows</a></b>
  &nbsp;·&nbsp; <a href="#install">Install</a>
  &nbsp;·&nbsp; <a href="#limits">Limits</a>
  &nbsp;·&nbsp; <a href="https://anuranborah99-ui.github.io/md102_control/">Website</a>
  &nbsp;·&nbsp; <a href="CHANGELOG.md">Changelog</a>
</p>

ASUS has no settings app for the Wireless Mouse MD102. MD102 Control adds one. It changes what the buttons do, adjusts scrolling and the pointer, and shows the battery level. It is one file with no installer.

## Buttons and gestures

The wheel button and both side buttons can each do one of about 40 actions, such as copy, paste, close tab, Task View, media keys, a custom shortcut, or opening a program or website. A long press can do something else.

- **Hold and scroll:** hold the wheel button to change the volume, the right button to switch tabs, Back to zoom, or Forward to change track. All four can be changed.
- **Gestures:** hold the wheel button and move up, down, left or right.
- **Auto-scroll:** set a button to scroll by moving the mouse, in any app.
- **Precision mode:** hold a button to slow the pointer for fine work.

## Scrolling and pointer

<p><img src="docs/images/settings.webp" width="100%" alt="The Scrolling and Pointer pages, each with a test pad"></p>

- **Scrolling:** lines per notch, smooth scrolling, speed from 25% to 1000%, acceleration and reverse direction.
- **Sideways:** Shift and the wheel scroll left and right in every app, including Excel, Word and PowerPoint.
- **Pointer:** speed and the Windows precision setting.

Each page has a test pad. Buttons and gestures you try there are shown but not carried out.

## Home page

<p><img src="docs/images/playground.webp" width="100%" alt="The home page with cards for clicks, scrolling, travel, actions and apps"></p>

The home page counts clicks for each button, scrolling, pointer travel, the actions you use most and the apps you click in most. Cards can be moved and hidden. The counts stay on your PC, and you can turn them off.

## Battery

<p><img src="docs/images/battery.webp" width="100%" alt="The battery page with the level, days left and history"></p>

The battery level is shown in the window and the tray, with a warning when it is low. This needs a Bluetooth connection.

## Other settings

- **Double-click fix:** ignores the extra click from a worn switch. Adjustable from 10 to 250 ms.
- **General:** swap the left and right buttons, double-click speed, ClickLock, show the pointer with Ctrl, start with Windows.

## Install

1. [Download MD102Control.exe](../../releases/latest/download/MD102Control.exe), put it in any folder and run it.
2. To pair the mouse, slide the switch underneath to Bluetooth and hold the pairing button for 3 seconds. Then add it in **Settings › Bluetooth & devices**.
3. Change what you like. Settings apply and save at once.

Windows may warn that the app is not signed. Choose **More info**, then **Run anyway**.

Closing the window leaves the app in the tray. To quit, right-click the tray icon and choose **Exit**.

**To update**, exit the app and run the new file. Settings are kept in `%APPDATA%\MD102Control`. Use **About › Export settings** to move them to another PC.

**To remove it**, turn off **Start with Windows**, exit, then delete the exe and `%APPDATA%\MD102Control`. Windows mouse settings go back to what they were when you exit.

## Limits

- **DPI cannot be changed from the PC.** It is stored in the mouse. Hold the left button and the wheel for 3 seconds to step through 800, 1000 and 1600.
- **The battery level is not available over the USB dongle.**
- **Settings apply to every mouse and touchpad.** Windows does not tell apps which mouse was used.
- **Apps that run as administrator are not affected** unless MD102 Control also runs as administrator.

## Lights on the mouse

| Light | Meaning |
|---|---|
| Blue, flashing fast | Pairing |
| Blue, steady | Connected by Bluetooth |
| Red, flashing | Battery below 20% |
| White, 1, 2 or 3 blinks | DPI is 800, 1000 or 1600 |

## Build

Double-click `build.bat`. It uses the C# compiler in Windows and writes `dist\MD102Control.exe`. Nothing has to be installed.

The app is C# 5 with WPF on .NET Framework 4.8. `src/MouseEngine.cs` handles the mouse, `src/InputSender.cs` sends keys and clicks, `src/Battery.cs` reads the battery, and `src/UI` has the windows.

To publish a version, raise it in `src/TrayApp.cs` and `src/AssemblyInfo.cs`, add `notes/vX.Y.Z.md`, and update `notes/releases.json`, `docs/releases.html` and `CHANGELOG.md`. Merging to `main` does the rest.

## Licence

[MIT](LICENSE). Not made by or connected to ASUS. The pictures are of the real app with sample counts.
