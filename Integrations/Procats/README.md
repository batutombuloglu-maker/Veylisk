# Procats Windows adapter

This optional adapter targets the Procats 2.2.9 source tree. It runs inside Procats for Windows. The web app, Android client and cloud configuration stay unchanged.

## Build

1. Build the web assets from the Procats 2.2.9 source following its own build instructions. Retain the Procats project's installed dependencies, including esbuild-wasm.
2. Make a clean staging copy of the Procats Windows project with the matching web assets in its www directory. Keep your original source and installation intact.
3. Run the following commands from this directory. Replace the example paths with the two project folders.

```powershell
node prepare.cjs C:\staging\Windows
node bundle.cjs C:\source\Procats C:\staging\Windows
node --test checks.mjs
```

4. Build the staged Windows project with its existing Electron build process. Install the resulting app under the default per-user Programs folder. Keep its executable and resources together.
5. Open your plan in Procats. In Veylisk choose Focus, then the second page. Leave Procats running. If an update replaces the adapted build with a standard one, the link will wait for a compatible client again.

The link uses the current user's Windows session. A new page connection starts a new revision sequence. Commands with a mismatched revision are rejected. The next task is selected using the local day and the original task order. Missed tasks do not count as completed. Use Procats to revisit them.
