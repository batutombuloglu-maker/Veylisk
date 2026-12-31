# Release history

The timeline starts with the earliest complete source archive available. Versions through 0.14.0 were imported in release order. Git timestamps record the import, not the original development dates. The original two-part version labels have a trailing zero in Git tags.

Historical snapshots are provided for comparison. Use the current release for desktop use.

## 0.24.0 · Procats focus

- Keep the original Focus page and optionally show a second page with Procats controls.
- Show the current study subject or break and time remaining in the compact capsule.
- Edit today's next task, its minutes and question count. Check for stale edits before applying them in Procats.
- Close the local link on session lock and discard the displayed record on disconnect.

## 0.23.1 · Memory and stability

- Add optional Low RAM mode under Appearance and shrink the idle capsule's drawing area in Smooth mode.
- Reuse the calendar and existing alert cards when notifications change. Release dismissed cards and refresh the date after midnight.
- Reduce allocations during window scans and refresh dock entries when a window handle changes owners.
- Keep selected desktop shortcuts available when Windows handles the Start key.
- Coordinate simultaneous web panel launches and cancel pending sleep when playback begins.
- Keep rollback versions and their expected file hashes together.

## 0.23.0 · Desktop gestures

- Route Search, Notifications, Quick Settings and Task View to individually selectable Veylisk panels.
- Browse open windows in groups of six, switch desktops and create a desktop.
- Pair Veylisk alerts with a monthly calendar. Select a date to open the full calendar.
- Release unused launcher and web warm-up resources after one minute of inactivity.

## 0.22.1 · Dock and panel fixes

- Refresh media before showing a hidden dock. Decode cover art off the UI thread and retry late thumbnails.
- Recheck game icons after the splash screen and load web shortcut icons on demand. Prepare scrolling resources after first paint.
- Retry taskbar handoff if Explorer replaces its window during sign-in. Refresh the monitor, icons and Windows key handling on wake.
- Release detached views and idle Start previews. Keep Gmail and WhatsApp available while reducing the memory target of hidden panels.

## 0.22.0 · Desktop reliability

- Remove the Tools hub, its shortcut and its background monitors. Keep the system monitor and move unread counts and download progress to Taskbar settings.
- Start taskbar recovery protection earlier and let the dock appear before app discovery finishes.
- Recheck the selected display's Windows taskbar after Explorer recreates it, the session unlocks or the PC wakes. Handle the Windows key independently of rendering.
- Look up packaged app logos and retry icons that arrive after a splash screen. Improve contrast for monochrome icons.

## 0.21.1 · Maximized desktop windows

Keep the capsule and dock available when a frameless desktop app fills the screen. The fix covers maximized windows with standard minimize and maximize controls, including the observed Zen and ChatGPT window styles.

## 0.21.0 · Tools hub and desktop access

Bring both bars forward with Ctrl + Shift + F10. The hub groups screen tools, conversion, translation, Windows security status, phone options, gaming indicators and local reports. The dock can show badges and downloads. Appearance adds theme previews, wallpaper color and transition controls.

[Read the setup notes and platform requirements](docs/releases/v0.21.0.md)

## 0.20.0 · Fullscreen dock and folding shortcuts

Reveal the dock with a deliberate edge pause in fullscreen or tap the Windows key for Start. The dock loads icons in the background, retries late game icons and styles its window menus. The Apps row slides to the left and remembers its position.

[Release notes](docs/releases/v0.20.0.md)

## 0.19.0 · Spatial audio and illustrated holidays

Switch spatial sound on supported Windows 11 devices and choose Dolby Access presets from Audio output. Calendar illustrations now scale with the display. The dock uses the identity of the hosted app to resolve missing icons.

[Release notes](docs/releases/v0.19.0.md) · [Source tag](../../tree/v0.19.0)

## 0.18.1 · Volume feedback

The dock and capsule now use the same Windows volume events. The latest level wins when you hold a volume key. Mute has its own label, and the slider follows external changes even when it has keyboard focus.

[Release notes](docs/releases/v0.18.1.md) · [Source tag](../../tree/v0.18.1)

## 0.18.0 · Calendar reminders and dock notifications

Right-click a date to schedule a reminder. Illustrated dates highlight holidays and anniversaries. The bell opens a local notification panel and the hidden-icons menu follows the dock arrow. Startup prioritizes the dock and capsule before optional widgets.

[Release notes](docs/releases/v0.18.0.md) · [Source tag](../../tree/v0.18.0)

## 0.17.0 · Faster Start and dock controls

Start prepares the first page of icons and can pin local apps from a file picker. The dock now has its own volume and power controls. Web panels can prepare a blank view on hover. The Wi-Fi panel shows transfer rates, and calendar illustrations move to the selected date.

[Release notes](docs/releases/v0.17.0.md) · [Source tag](../../tree/v0.17.0)

## 0.16.0 · Weather in the compact capsule

The compact view alternates between media or the date and a cached local forecast. The clock and battery stay in place. Instagram is excluded from provider matching. The dock prepares earlier, and routine audio, network and window checks run in the background.

[Release notes](docs/releases/v0.16.0.md) · [Source tag](../../tree/v0.16.0)

## 0.15.1 · Faster first reveal

After startup, the auto-hidden dock prepares its layout once during idle time. Each app’s shortcut menu is built when you right-click it. This reduces the work triggered by the first trip to the screen edge. A verified 0.15.0 installation can now be restored from Settings after an upgrade.

[Release notes](docs/releases/v0.15.1.md) · [Source tag](../../tree/v0.15.1)

## 0.15.0 · Separate Start pins and smoother scrolling

Start keeps its own pages of pinned apps. Search includes additional local shortcuts and registered programs. Short gestures move the list in smaller steps, with three speed options under System. The launcher now draws only nearby rows, loads icons in the background and keeps the caret aligned with the search text.

[Release notes](docs/releases/v0.15.0.md) · [Source tag](../../tree/v0.15.0)

## 0.14.1 · English on first launch

New profiles open in English. Existing profiles retain their saved language. Switch between English and Turkish in Settings → System → Language.

[Source tag](../../tree/v0.14.1)

## 0.14.0 · Notifications, sound and battery history

A private notification list, per-app volume, 24-hour battery chart, weather alerts and a Windows clipboard view join the quick controls. Sensor readings depend on the hardware.

[Source tag](../../tree/v0.14.0)

## 0.13.0 · Display profiles and rollback

Each display remembers its layout and motion settings. The app can check for new versions and restore a verified previous installation when a matching backup exists.

[Source tag](../../tree/v0.13.0)

## 0.12.0 · Liquid Island becomes Veylisk

Media controls move to a dedicated tab. A district forecast, illustrated calendar dates and battery power estimates join the capsule. Existing profiles keep the LiquidIsland folder.

[Source tag](../../tree/v0.12.0)

## 0.11.3 · A configurable app strip

Gmail joins the web panels. Settings now control which app shortcuts appear. The vault has separate profile and region options.

[Source tag](../../tree/v0.11.3)

## 0.11.2 · Panel switching and keyboard fixes

Hide a panel and return to it from the same icon. A separate Bitwarden view joins the toolbar. Moving the exit shortcut to Ctrl + Shift + F11 frees AltGr + Q on Turkish keyboards.

[Source tag](../../tree/v0.11.2)

## 0.11.1 · Reopening a web panel

A panel can reopen after closing. A retry control handles WebView2 startup failures while preserving the local web profile.

[Source tag](../../tree/v0.11.1)

## 0.11.0 · Web panels, media and calendar

WhatsApp, ChatGPT and Gemini open in WebView2 panels. The calendar highlights Turkish holidays and anniversaries. Media previews use matching windows when available.

[Source tag](../../tree/v0.11.0)

## 0.10.0 · Quick settings and battery states

The capsule gains Wi-Fi and Bluetooth lists, audio routing, brightness and power controls. Battery symbols distinguish charging, mains power and energy saver.

[Source tag](../../tree/v0.10.0)

## 0.9.0 · Installed apps and Spotify shortcuts

Start combines Windows app registrations with local shortcuts. Search for a packaged app such as Spotify, pin it and open it from the dock.

[Source tag](../../tree/v0.9.0)

## 0.8.0 · A steady dock on hover

The dock keeps its footprint as the pointer moves across icons. Optional icon magnification stays inside the dock.

[Source tag](../../tree/v0.8.0)

## 0.7.0 · Edge reveal and Windows key support

Move the pointer to an edge to reveal the dock over a maximized window. A tap on the Windows key opens Start while key combinations pass through.

[Source tag](../../tree/v0.7.0)

## 0.6.0 · Start menu and taskbar recovery

A new launcher groups pinned apps, search and power controls. The dock can take the place of the Windows taskbar while the app runs. A separate recovery process helps restore it on exit.

[Source tag](../../tree/v0.6.0)

## 0.5.0 · A desktop capsule and dock

The first surviving snapshot combines a top panel, a dock for open windows, desktop widgets and an agenda. The Windows taskbar stays visible on first launch.

[Source tag](../../tree/v0.5.0)
