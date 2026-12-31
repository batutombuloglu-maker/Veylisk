<p align="center"><img src="docs/banner.svg" alt="Veylisk for Windows x64. A floating dock and a little more room to work." width="100%"></p>

<p align="center"><a href="../../releases/latest"><strong>Download for Windows</strong></a> · <a href="#first-launch">First launch</a> · <a href="CHANGELOG.md">Release history</a> · <a href="docs/DEVELOPMENT.md">Build from source</a></p>

# Veylisk

Veylisk puts a floating dock at the edge of your Windows desktop and a compact panel at the top. Move the pointer to the edge to reach your apps. Move away and a maximized window keeps the whole screen.

The top panel expands for media controls, quick settings, a calendar and notifications. You can change the volume of a single app, check the next few hours of weather or pin a clipboard item without switching away from your work.

<p align="center"><img src="docs/images/preview.png" alt="A sample message in the compact notification panel" width="418"></p>

## First launch

1. Download the **Windows x64 ZIP** from [Releases](../../releases/latest) and extract it. The binaries are unsigned. A SHA-256 checksum accompanies the ZIP.
2. Run **`LiquidIsland.exe`** to try the portable app or **`LiquidIsland-Setup.exe`** for a per-user install. The original file names preserve compatibility with earlier releases.
3. Press **Ctrl + Alt + I** to open Settings. New profiles start in English. Go to **System → Language → Türkçe** to switch to Turkish. An existing profile keeps its saved language.

> [!IMPORTANT]
> By default, Veylisk temporarily hides the Windows taskbar on the selected display and opens its launcher when you tap the Windows key. You can change both behaviors in **Settings → Taskbar**. **Ctrl + Shift + F11** restores the Windows taskbar and closes Veylisk. If another program owns that shortcut, use **Exit Veylisk** in Settings.

Designed for **Windows x64** with **.NET Framework 4.8**. The optional web panels require the Microsoft Edge WebView2 Runtime. Windows can restrict radio, brightness and power controls depending on drivers and permissions.

## Find your apps at sign-in

The dock can appear while Windows is still listing installed apps. Veylisk checks window icons again after a splash screen closes and can use an installed app's package logo when the window has no icon. If no source supplies an image, you may see an initial instead.

Use **Settings → Taskbar** to turn on unread counts or download progress. Wallpaper colors, light theme scheduling and animation speed are in **Appearance**. The system monitor is still in the top panel.

**Ctrl + Shift + F10** brings both bars forward. You can also pause at the top center to expand the capsule, including over a windowed ChatGPT session.

## Keep shortcuts within reach

Select **Apps** to slide the web shortcuts out to the left. Select the arrow again to fold them away. Veylisk remembers your choice when you switch panels or restart. Choose which apps appear in **Settings → Top bar**.

<p align="center"><img src="docs/images/drawer-closed.png" width="47%" alt="Quick settings with the Apps row folded"> &nbsp; <img src="docs/images/drawer-open.png" width="47%" alt="The same panel with six shortcuts visible"></p>

## Use the dock in fullscreen

Tap the **Windows key** for Veylisk Start and the dock. In fullscreen Hide or Strip mode, pause at the dock edge for about 280 ms to reveal the dock without opening Start. Disable this gesture in **Settings → Taskbar** if you use the screen edge in games. Windows key shortcuts retain their usual behavior.

Borderless fullscreen is recommended for games. Exclusive fullscreen, elevated windows and gaming keyboards with a Windows key lock can limit these controls. A game that does not provide a usable icon gets an initial while the dock waits for one.

## Focus with Procats

<p align="center"><img src="docs/images/study.png" width="512" alt="A physics session and the fourth of five tasks, with minutes, questions, Done and Missed controls"></p>

Open **Focus** in the top bar. The first page keeps Veylisk’s independent timer and stopwatch. With Procats installed in the default Windows location, select **1 / 2** to enable its companion page. The page remembers your choice. You need a running [compatible Procats Windows build](Integrations/Procats/README.md) with an open study plan. The stock Procats 2.2.9 installer does not include the adapter.

- Control the Procats timer and stopwatch. Choose your subject and configure study and break cycles in Procats. During a running session the compact bar rotates through the subject and time left, media and weather when available.
- Work through today's tasks in plan order. **Save** updates the current task’s total minutes and questions. **Done** and **Missed** save both fields and advance to the next unmarked task.
- A timed session linked to a subject counts separately in Procats. Avoid entering that same time again on a task.
- Disable the link under **Settings → Capsule**. Without Procats, Focus keeps its single-page layout.

## Desktop gestures

With taskbar replacement on, choose which panels Veylisk opens under **Settings → Taskbar**. Turn off an individual panel to use its Windows equivalent. Touchpad gestures follow the action assigned in Windows. The app leaves the gesture assignments intact.

<p align="center"><img src="docs/images/notification-calendar.png" width="320" alt="Veylisk notification center with privacy, mute and clear controls above the calendar"></p>

| Shortcut | Action |
| --- | --- |
| Win + Tab | Browse open windows on the current desktop. Use arrow keys and Enter to switch. Page Up and Page Down change pages. |
| Win + S or Win + Q | Search installed apps and local shortcuts. |
| Win + N | Review Veylisk alerts and open a date in Calendar. |
| Win + A | Open the capsule’s quick controls. |

Right-click Start to open the window switcher. Use the bottom row to move to a neighboring desktop or create one. The switcher displays up to six live previews at once. Turn off **Live previews** in Taskbar settings to show icons and titles only.

Windows can briefly show its own panel when a gesture opens it directly. Detection depends on the Windows build and language. Veylisk recognizes English and Turkish shell panels. Windows notifications outside Veylisk’s own history remain in Windows. Other gestures such as switching desktops directly keep their normal behavior.

**Settings → Audio & media → Reduce memory after 1 min idle** releases the prepared Start view, trims cached icons and closes the unused blank web view. The next launch may take a little longer.

## Memory and rendering

Veylisk uses the default Windows graphics path on a fresh install. To reduce memory use, try **Settings → Appearance → Low RAM mode** and restart Veylisk. Software rendering may use more CPU during animations. Turn the switch off to restore the default.

Idle savings under **Audio & media** works independently. After a minute of inactivity it shrinks the drawing area of the collapsed capsule in Smooth mode. The full animation area returns when you open it.

## Weather at a glance

<p align="center"><img src="docs/images/rotation-media.png" width="244" alt="A sample YouTube track beside the clock and battery"> &nbsp; <img src="docs/images/rotation-weather.png" width="244" alt="The same capsule showing 18 degrees Celsius and partly cloudy skies"></p>

Pick a district in the weather panel. Every nine seconds the left side of the capsule alternates between the current track and local conditions. When playback stops, the date takes the track’s place. The clock and battery stay put. Click the weather summary to open the forecast.

Turn this off under **Settings → Capsule → Rotate weather every 9s**. With a saved location, the compact view shares the forecast panel’s 15-minute refresh cycle. The examples above use sample data.

## Pin an app to Start or the dock

Open **Start → All apps**, or type a name. Select **Start** to put an app on your Start page and **Dock** to keep it at the edge of the screen. A check mark shows where the app is pinned. Select it again to remove the pin. After the first 12 pins, use the arrows under the grid to change pages.

<table>
<tr><td width="50%"><img src="docs/images/start.png" alt="Start with 12 pinned apps and shortcuts to personal folders"></td>
<td width="50%"><img src="docs/images/start-search.png" alt="Task Manager pinned to Start with a separate Dock button"></td></tr>
</table>

- Click **+** to pin a local application or shortcut that Windows left out of the list. Choose a trusted **.exe** or **.lnk**. The file stays in its original location.
- Press **F5** to refresh the list after installing an app. Use **Page Up** and **Page Down** to move between pages of pins.
- If two-finger scrolling feels too fast, open **Settings → System → Scroll speed → Slow**. This setting applies to Veylisk lists. Web pages and other Windows apps keep their own scrolling behavior.

## Controls beside the dock

Click the speaker for a volume slider and mute switch. Right-click to mute or restore sound. The dock and capsule follow Windows volume changes, including keyboard volume keys. Click the battery to change the power mode for your current power source. Press **Esc** or click outside the panel to dismiss it. The up arrow opens the Windows hidden-icons menu next to the arrow on supported English and Turkish desktops. Veylisk keeps the menu within the selected display.

<p align="center"><img src="docs/images/volume.png" width="292" alt="Volume slider beside the dock"> &nbsp; <img src="docs/images/power-mode.png" width="292" alt="Power efficiency, balanced and performance modes"></p>

Click Wi-Fi to see current download and upload rates in the top panel. The arrows show traffic on connected wireless adapters. A dash means Veylisk is waiting for a valid reading.

<p align="center"><img src="docs/images/wifi.png" width="514" alt="Wi-Fi panel with sample networks and wireless transfer rates"></p>

**Settings → Audio &amp; media → Warm up web panels** prepares one blank browser view when you hover over a web shortcut. Turn it off to minimize speculative memory use. Select a panel’s icon again to hide it and return to the same page later. Bitwarden locks on hide.

Hidden panels request a lower memory target. Veylisk keeps Gmail and WhatsApp available for new messages and skips suspension while audio plays. In the standard fast mode, it asks WebView2 to suspend silent Spotify after about 30 seconds and other eligible panels after about 45 seconds. Power saving or disabling warm-up shortens the wait. Delivery of messages still depends on the service and notification permissions.

## Spatial sound and Dolby profiles

Open **Quick settings → Audio output**. Choose **Off**, **Windows Sonic** or **Dolby Atmos** for the default output. Supported formats depend on the device, driver and installed audio software.

<p align="center"><img src="docs/images/effects.png" width="514" alt="Audio output with Dolby Atmos selected, profile presets and an app volume slider"></p>

With Dolby Atmos selected and Dolby Access installed, choose **Dynamic**, **Game**, **Movie**, **Music**, **Voice** or one of three **Custom** profiles. Veylisk opens Dolby Access if needed. The Windows sound panel can briefly appear while switching formats. Use the Windows or Dolby Access link if the provider does not expose the required controls.

## Reminders and notifications

Right-click a date in **Calendar** or select a date and click **+**. Enter a reminder and a future local time in 24-hour format. Press **Enter** to save, or **Esc** to cancel. A small line marks the date. Select the date and click the reminder to edit or delete it.

<table>
<tr><td width="50%"><img src="docs/images/reminder.png" alt="Adding a reminder for 14:30 on December 28"></td>
<td width="50%"><img src="docs/images/reminder-saved.png" alt="December 28 marked with a line and a saved reminder below the calendar"></td></tr>
</table>

Reminders stay on this PC. Keep Veylisk running for on-time alerts. If you miss one while the app is closed, it appears when the app is running again and the screen is unlocked.

Click the **bell** on the dock to see Veylisk notifications. The dot indicates unread items. Turn on **Privacy** to hide personal previews or **Mute** to pause banners for this session. Clearing the list only affects Veylisk. Windows keeps its own notification history.

## A closer look

<table>
<tr><td width="50%" valign="top"><strong>Plan a day</strong><br><br><img src="docs/images/calendar.png" alt="December calendar highlighting a Turkish anniversary"><br>Original vector scenes mark holidays and historical dates in Türkiye. Select a date for the full illustration and caption.</td>
<td width="50%" valign="top"><strong>Check the forecast</strong><br><br><img src="docs/images/forecast.png" alt="Sample forecast for Çankaya with hourly conditions and a three-day outlook"><br>Pick a district in Türkiye to see hourly weather, UV, air quality and an optional rain alert.</td></tr>
<tr><td valign="top"><strong>Catch up on notifications</strong><br><br><img src="docs/images/notifications.png" alt="Sample WhatsApp, Gmail and download events"><br>Preview text stays hidden by default. Site notifications depend on the loaded panel and its permissions.</td>
<td valign="top"><strong>Reuse something you copied</strong><br><br><img src="docs/images/clipboard.png" alt="A pinned text sample and an image in the clipboard panel"><br>Pin a Windows history item or choose how long unpinned items stay visible in Veylisk.</td></tr>
</table>

<sub>English test-profile screenshots. Notifications and clipboard items are fictional. The weather panel uses an example district.</sub>

### Sound and power

- **Quick settings → Audio output** groups audio sessions by application on the default output. Multiple browser tabs can share a control.
- **Performance → Battery** shows net charging or discharge power and estimated time to selected thresholds. The history view charts up to 24 hours of samples taken while the battery discharges.
- A missing reading appears as a dash. Battery temperature, cycle count and headset charge depend on the device.

<p align="center"><img src="docs/images/power.png" alt="Four sample battery states showing discharge, charging, plugged in and battery saver" width="448"></p>

<details>
<summary><strong>Choose your apps and widgets</strong></summary>

Open **Settings → Top bar** to add or remove a supported shortcut. Click the same app icon again to hide its panel. Web sessions are separate from native desktop apps. Some services restrict sign-in from embedded browsers.

![App shortcut settings](docs/images/apps.png)

![Widget picker](docs/images/widgets.png)

</details>

## Privacy and recovery

- Veylisk keeps up to 32 notifications in memory and clears them on screen lock. It does not read the entire Windows notification center.
- The clipboard view reads existing Windows history while open. Pins store a digest of the item ID. A filter skips recognizable password-manager data, but unidentified text may still appear. Auto-clear affects the Veylisk list only.
- Preferences, notes, local power samples and web profiles can remain on the device under `%LOCALAPPDATA%\LiquidIsland`. Avoid sharing this folder or exported profiles.
- Weather requests use the selected district. Background rain checks and monitoring for completed browser downloads are opt-in. Update checks can use a local folder or an explicitly configured GitHub repository.

See [data handling and recovery](docs/PRIVACY.md) for details.

## Project timeline

The project began as **Liquid Island**. The earliest complete archive is **0.5**. **0.12.0** introduced the Veylisk name. Each preserved version has a source tag, an English summary and a version banner. The [changelog](CHANGELOG.md) distinguishes imported snapshots from the new English-first release.

[Architecture and testing](docs/DEVELOPMENT.md) · [Credits and third-party notices](docs/NOTICES.md)
