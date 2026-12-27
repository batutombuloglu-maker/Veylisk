# Build and test

## Windows build

Use Windows x64 with .NET Framework 4.8, WPF and Windows Runtime metadata. From the repository root, run these commands in Command Prompt.

```bat
Source\Build.cmd
Source\Package.cmd
```

The first command builds the portable executable. The second rebuilds it and embeds it in the installer. The project uses the Framework MSBuild compiler and the WebView2 files distributed under [their own terms](NOTICES.md).

## Where to look

| Concern | Source | Design decision |
| --- | --- | --- |
| First launch | [Core](../Source/Core.cs), [Preferences](../Source/Preferences.cs) | A new profile defaults to English. Loading a saved language takes precedence. |
| Edge reveal | [DockReveal](../Source/DockReveal.cs), [WorkArea](../Source/WorkArea.cs) | Auto-hide overlays the desktop. Fixed mode can reserve work area. |
| Start | [Launcher](../Source/Launcher.cs), [AppCatalog](../Source/AppCatalog.cs) | Prepare one first page after indexing. Check the theme, language, catalog and pins before reuse. |
| Dock controls | [DockControls](../Source/DockControls.cs) | Anchor to the clicked button, hold auto-hide while open and dismiss on loss of focus. |
| Web panels | [ChatPane](../Source/ChatPane.cs) | Claim or expire a single unused view. Keep vault profiles isolated. |
| Recovery | [Recovery](../Source/Recovery.cs) | A helper monitors the app while the Windows taskbar is hidden. |
| Compact view | [Compact](../Source/Compact.cs), [Weather](../Source/Weather.cs) | Rotate the left cell on a monotonic clock. Reuse forecast data and keep the clock and battery positions independent of the title. |
| Audio | [Mixer](../Source/Mixer.cs) | Apply volume changes to the selected session IDs. |
| Power | [PowerHistory](../Source/PowerHistory.cs) | Sample discharge at minute intervals and group samples into 20-minute chart bars. |
| Data minimization | [Notices](../Source/Notices.cs), [ClipView](../Source/ClipView.cs) | Bound notification memory, load small previews on demand and avoid a second clipboard archive. |

## Local checks

The installer supports `LiquidIsland-Setup.exe --verify` to compare its payload with the portable binary alongside it. This is a consistency check, not a signature.

For the interactive desktop test suite, use a new private directory on a test machine. The tests open windows and can capture local app information in screenshots. Keep the output out of Git.

```bat
LiquidIsland.exe --test "%TEMP%\Veylisk-check-%RANDOM%"
```

Use `--test-dock` for focused checks of logo lookup, edge gestures, the shortcut drawer, window controls and a borderless test window. This test calls the Windows key routing logic directly. It does not inject keys or launch games.

Use `--test-release` instead to include the example weather request. Check the results file for completion and individual checks. Web sign-in and headset battery reporting still need independent verification. Never include raw local reports in a release.

## Publish a new version

Keep the assembly, installer, manifest, update checker and notes in sync. Add an English entry under `docs/releases/vX.Y.Z.md`. Review the changes and locally test the release before pushing its version tag. The release workflow checks the tag, builds on Windows, verifies the installer payload, and publishes only the prepared ZIP and checksum. A normal branch push does not publish a release.
