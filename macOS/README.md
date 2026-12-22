# RS3 PiP for macOS · experimental preview

Native Swift / AppKit port for macOS 14 Sonoma or newer. The build targets Apple Silicon and Intel. The Windows build and release are independent. This port needs real Mac testing with the game before a public release.

## Build locally on a Mac

Install Xcode command line tools with `xcode-select --install` if needed. From the repository root, run:

```sh
bash macOS/build.sh
open "macOS/out/RS3 PiP.app"
```

The build also creates a universal ZIP and SHA256.txt under macOS/out. The signature is ad hoc for local development. It is not a Developer ID signature and the app has not been notarized. Gatekeeper may block downloaded builds. For testing, build locally from reviewed source. Do not disable system security. The GitHub Actions workflow runs the same build and uploads test artifacts only.

## Use

1. Start RuneScape in windowed mode and leave it unminimized. Launch RS3 PiP. It lives in the menu bar, with no Dock window.
2. Allow screen recording for RS3 PiP in System Settings > Privacy & Security > Screen Recording (or Screen & System Audio Recording). Quit and reopen the app if prompted. Rebuilt ad hoc copies may require permission again.
3. Switch to another app. Click the preview to activate RuneScape, drag to move or pull an edge to resize. Right-click for the menu. Use **Keep PiP visible in game** to pin it.
4. Use **Select / edit region** for the main crop or **Indicators** for independent slots. The editor uses a still frame in a separate window. Drag to select, move or resize. Return confirms, Esc cancels and Delete lets you redraw. Select four in order goes top left, top right, bottom left, bottom right.
5. Scroll over the main image or use the menu slider (25–800%). Zoom never changes the indicators. Hidden indicators retain their regions. The panel and crops are saved in local UserDefaults.

A single ScreenCaptureKit stream requests up to 15 fps. The app scans for visible game windows owned by RuneScape, RuneScape 3 or rs2client. It never falls back to capturing the whole screen. If the Mac client uses another name, report the exact process name from Activity Monitor. Multiple windows in the same process share activation. Keep the game on the same desktop during initial testing. Audio is off. Frames are processed in memory only. There is no telemetry, disk recording or game input automation.

## Test checklist

Verify first-run permission denial and retry. Check live movement when covered, focus switching, edges, crop orientation, all four counters, zoom, pinning and persistence after quitting. Test a resized client, a Retina display, game restart and menu bar Quit. When reporting issues include macOS version, CPU type and game process name. Avoid sharing screenshots containing private chat.
