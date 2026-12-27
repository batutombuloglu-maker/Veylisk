# Privacy and recovery

## Tools and optional monitoring

- **Screen tools** read just the region you select on the configured display and put recognized text on the Windows clipboard. Windows clipboard history or sync can retain that text. The recording shortcut opens the system recorder, which controls consent, capture and storage.
- **Translation** uses Windows accessibility selection on the optional shortcut. Password fields and the active embedded vault are excluded. Some apps do not label sensitive fields correctly. Choosing a target language opens a Google Translate URL with the text, which may appear in browser history. Avoid confidential content. Rates come from a fixed ECB address without your amounts.
- **Security** uses Windows usage records, active interface traffic summaries and local protection status. Sensor records can be incomplete. Scans use the installed Microsoft Defender command line for a file you choose. Windows protection and cloud settings apply. The optional startup watcher stores fingerprints of Run entries and startup paths locally for comparison after restart. Turning it off removes the baseline.
- **Phone** saves a fingerprint of the paired device identifier and excludes it from settings exports. Phone Link detection checks for visible answer and decline controls. It does not save numbers or caller names.
- **Gaming** uses fullscreen focus as a heuristic, so non-game software can match. Only Veylisk caches and inactive web panels are targeted. The optional PresentMon reader checks a recent portion of a CSV chosen for this session. It never starts another monitoring tool. The last session summary stays in memory.
- **Daily report** stores averages of system CPU and memory use, the main process's peak private memory and sample counts in performance-week.json. It keeps the most recent seven calendar days while the app runs. Use Delete reports to erase the file.
- **Dock and themes** use numeric window title prefixes, Veylisk alert counts, download metadata and a small local wallpaper sample. Counts depend on the app. Browser data can be unavailable or delayed.

## What stays on this PC

The application uses `%LOCALAPPDATA%\LiquidIsland` for compatibility. A profile can include plain-text notes, tasks, pinned paths, location preferences and display settings. The uninstaller leaves personal settings in place. Review any profile before sharing it.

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
