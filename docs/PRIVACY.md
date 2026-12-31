# Privacy and recovery

## Optional Procats link

Selecting the second Focus page enables a Windows named pipe between the two desktop applications. Veylisk checks the connecting executable path. The link uses a per-run local rendezvous file, removed when the listener closes. Veylisk retains the enabled flag and page preference. The current subject, timer, stopwatch, next task title, task counts and totals are used in memory. No Procats credentials or account identifiers are needed. The compact view can display your subject on screen.

Only a compatible running Procats Windows client can send data. Procats handles its own local storage and any cloud synchronization. Changes submitted from Veylisk affect your actual plan. The link does not queue edits while disconnected. Disable it under **Settings → Capsule**.

## Dock and appearance

Version 0.22 removes the Tools hub and stops its optional monitoring. Previously saved local data, including performance-week.json if you enabled daily reports, is left in place. The new version does not use those reports.

- **Dock and themes** use numeric window title prefixes, Veylisk alert counts, download metadata and a small local wallpaper sample. Counts depend on the app. Browser data can be unavailable or delayed.

## What stays on this PC

The application uses `%LOCALAPPDATA%\LiquidIsland` for compatibility. A profile can include plain-text notes, tasks, pinned paths, location preferences and display settings. The uninstaller leaves personal settings in place. Review any profile before sharing it.

- **Desktop gestures** · While replacing the taskbar, Veylisk checks foreground window classes, shell process paths and system panel names locally. The Windows key handler recognizes enabled panel shortcuts without recording typed text. If Windows opens a recognized panel directly, Veylisk checks that it is still in front before dismissing it with Escape. If activation fails, Veylisk briefly registers F23 to request focus for its panel. Task view uses window titles and icons in memory. Windows draws live previews directly. Veylisk releases these previews on page change, lock and close and saves no screenshots. Disable individual panels or live previews under Taskbar.
- **Start** · Search combines the Windows apps list, local Start menu and Desktop shortcuts, registered application paths and a list of Windows utilities found on disk. Search runs on this PC. Start and dock pins can include local file paths and are saved in the user profile.
- **Reminders** · The local profile stores reminder text in plain text and the selected time in UTC. The calendar displays the time in the current time zone. Delete the reminder from Calendar or Tasks to remove it from the profile. Clearing notifications does not delete a task.
- **Notifications** · The dock and top panel share up to 32 Veylisk alerts in memory. The list clears on lock and exit. Veylisk does not request access to the full Windows notification history. Privacy mode removes personal previews. The optional Downloads watcher checks for browser temporary files being renamed in the local Downloads folder. It does not inspect their contents.
- **Clipboard** · Windows owns the history. Veylisk displays up to 25 entries and limits image thumbnails to four. It remembers pinned item identifiers as hashes. Text and image previews are not stored by Veylisk. The app filters known sensitive formats and password manager names and skips recent in-app vault intervals. Filters cannot identify all secrets, and clearing the panel does not clear Windows history.
- **Power** · A rolling local file holds up to 1,440 minute and watt pairs. Gaps in a graph can indicate charging, sleep or a closed app. Estimates vary with workload.
- **Volume** · The speaker controls listen for level and mute changes on the default output. This uses volume metadata and captures no sound.
- **Sound effects** · Veylisk reads spatial audio support from the default playback device. It uses Windows UI Automation to identify the selected Dolby Access profile and to select the requested option in the provider’s interface. A format change can open Windows Quick Settings and send the activation key to the focused sound option. No audio samples are captured.
- **Media** · Detection can use local media metadata and matching window titles. The optional live window preview can show surrounding content. Disable it before sharing the screen if needed.

- **Wi-Fi** · The panel reads byte counters from active wireless adapters. It keeps the previous sample in memory to calculate throughput. It does not run a speed test or read packet contents.
- **System tray** · The dock uses Windows UI Automation to invoke the hidden-icons button in Explorer. When Explorer exposes the overflow window, Veylisk positions it beside the arrow. It does not record the icon names. For running apps, Veylisk can look up the package identity of a hosted window or copy its icon in memory.

## Connections

Web panels load the providers’ sites using WebView2. With warm-up enabled, hovering over a regular web icon can start the WebView2 runtime with a blank view. Veylisk waits for a click before navigating to that provider. Bitwarden prepares its own browser environment on its region selection page and creates its controller only when you open the vault. Cookies and sessions may persist after the panel closes. Sign out on shared machines. The Bitwarden panel has its own browser profile. Never paste a password into an issue or test report.

Weather search sends the requested district to Open-Meteo geocoding. The forecast and air quality services receive selected coordinates rounded to three decimals. With a saved location, weather rotation is on by default. The visible compact capsule can refresh weather about every 15 minutes. Each nine-second switch reads the local cache. Turn off **Settings → Capsule → Rotate weather every 9s** to stop these compact-view requests. Rain alerts have their own switch and can also trigger periodic checks while the weather panel is closed. An optional GitHub update check looks up the latest release for the configured public repository. It does not install code automatically.

## Return to Windows

Open Settings with **Ctrl + Alt + I**. Disable taskbar replacement or choose **Exit Veylisk**. The exit shortcut is **Ctrl + Shift + F11**. A separate recovery process helps restore the Windows taskbar if the main process ends unexpectedly. If the app has already closed and the taskbar is still missing, run `LiquidIsland.exe --restore` from the extracted folder.

For a per-user install, exit the program before running the matching setup again to remove it. A rollback is available only with a verified backup of a supported previous build. A locally compiled binary may have a different hash.
