# Privacy and recovery

## What stays on this PC

The application uses `%LOCALAPPDATA%\LiquidIsland` for compatibility. A profile can include plain-text notes, tasks, pinned paths, location preferences and display settings. The uninstaller leaves personal settings in place. Review any profile before sharing it.

- **Start** · Search combines the Windows apps list, local Start menu and Desktop shortcuts, and registered application paths. Search runs on this PC. Start and dock pins can include local file paths and are saved in the user profile.
- **Notifications** · The bounded in-memory list clears on lock and exit. Privacy mode removes personal previews. The optional Downloads watcher checks for browser temporary files being renamed in the local Downloads folder. It does not inspect their contents.
- **Clipboard** · Windows owns the history. Veylisk displays up to 25 entries and limits image thumbnails to four. It remembers pinned item identifiers as hashes. Text and image previews are not stored by Veylisk. The app filters known sensitive formats and password manager names and skips recent in-app vault intervals. Filters cannot identify all secrets, and clearing the panel does not clear Windows history.
- **Power** · A rolling local file holds up to 1,440 minute and watt pairs. Gaps in a graph can indicate charging, sleep or a closed app. Estimates vary with workload.
- **Media** · Detection can use local media metadata and matching window titles. The optional live window preview can show surrounding content. Disable it before sharing the screen if needed.

## Connections

Web panels load the providers’ sites using WebView2. Cookies and sessions may persist after the panel closes. Sign out on shared machines. The Bitwarden panel has its own browser profile. Never paste a password into an issue or test report.

Weather search sends the requested district to Open-Meteo geocoding. The forecast and air quality services receive selected coordinates rounded to three decimals. With a saved location, weather rotation is on by default. The visible compact capsule can refresh weather about every 15 minutes. Each nine-second switch reads the local cache. Turn off **Settings → Capsule → Rotate weather every 9s** to stop these compact-view requests. Rain alerts have their own switch and can also trigger periodic checks while the weather panel is closed. An optional GitHub update check looks up the latest release for the configured public repository. It does not install code automatically.

## Return to Windows

Open Settings with **Ctrl + Alt + I**. Disable taskbar replacement or choose **Exit Veylisk**. The exit shortcut is **Ctrl + Shift + F11**. A separate recovery process helps restore the Windows taskbar if the main process ends unexpectedly. If the app has already closed and the taskbar is still missing, run `LiquidIsland.exe --restore` from the extracted folder.

For a per-user install, exit the program before running the matching setup again to remove it. A rollback is available only with a verified backup of a supported previous build. A locally compiled binary may have a different hash.
