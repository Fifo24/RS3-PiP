<img src="assets/RS3PiP.png" width="92" alt="RS3 PiP icon" align="right">

# RS3 PiP

A floating picture-in-picture preview for a windowed RuneScape 3 client. Keep an eye on the game while using another app, or pin the preview above the game itself.

**Windows 0.6.0** · [macOS 14+ experimental preview](macOS/README.md) · Unofficial project, unaffiliated with Jagex.

## macOS preview

See the [Mac build and test guide](macOS/README.md) for Apple Silicon and Intel. This preview uses screen recording permission, processes frames locally and saves preferences in UserDefaults. The macOS build has no Developer ID signature or notarization.

## Features

- Automatically show the preview when switching away from the game.
- Click to return to the game, drag to move and resize from any edge.
- Zoom in on a selected region and pin up to four live indicators.
- Restore window placement, zoom, selected regions and visibility on startup.

## Release status

This repository includes the source and build instructions. Check **Releases** for downloadable builds and their signing status. No signed release is claimed here. Keep Windows security protections enabled.

## How it works

The Windows app uses DWM thumbnails of the rs2client.exe window. The experimental Mac app uses ScreenCaptureKit for a single game window. It does not read game memory, inject code, automate gameplay or send clicks to the game. It stores coordinates and preferences locally. The app does not upload gameplay or save screenshots.

## Windows setup

Exit any previous copy from the tray, extract all files to a writable folder and run Start.cmd. This builds and launches dist/RS3PiP.exe using the Windows .NET Framework 4.x x64 C# compiler. Launch the EXE directly next time. Build.cmd builds without launching and writes dist/SHA256.txt. Local builds are unsigned and Windows may block them. Keep security protections enabled. For a published binary, check the release notes and verify its digital signature before launching.

## Window placement and icon

The window automatically saves its position and size in pixels to `%LOCALAPPDATA%\RS3PiP\window.txt` after a short pause in movement or resizing. The next launch fits the saved window into an available monitor's work area. From the tray menu choose **Reset window position and size** to return to 480 x 202 near the bottom right of the primary screen.

Build.cmd embeds RS3PiP.ico in the EXE. The tray uses the embedded icon, so the EXE can run by itself.

## Pick an area

1. Open RS3 in windowed mode. Right-click the tray icon or the preview and choose **Select / edit region...**.
2. Drag a rectangle around the chat box or health bar. Drag inside to move it, or drag an edge or corner to resize it. Minimum selection is 16 by 16 pixels. Delete clears the draft so you can redraw it.
3. Press Enter or double-click inside to apply. Esc or right-click cancels and preserves the previous settings.
4. Switch away from RS3 to see the crop, or check **Keep PiP visible in game**. Uncheck to resume automatic hiding when playing. Minimizing RS3 hides the preview in either mode.
5. Scroll over the preview to zoom in toward the pointer or zoom out. Right-click the preview or tray icon and drag the **Zoom** slider for live adjustment. Each tick doubles the magnification. 100% fits the entire selection. Below 100% adds black space. Above 100% displays a smaller part of the selection. Range is 25% to 800%. Choose **Fit selection** to reset zoom or **Show full game** to remove the crop.

Click the preview to focus RS3. Drag to move the preview or pull its outer 8 pixels to resize. Right-click for Exit. The app does not forward clicks to the game.

The main crop and up to four indicator crops are independent. The app remembers the main crop, zoom level and focus, in-game visibility and all four indicator rectangles and visibility flags in the same local window.txt file. No screen images are stored. Exit and delete this file to restore all defaults. The selection scales proportionally with the game window. If the game moves interface elements after resizing, edit the selection again. Avoid moving the game while selecting. Live frames depend on DWM, the driver and the game's background frame rate.

## Indicators

Right-click the tray icon or preview and open **Indicators**. Pick Top left, Top right, Bottom left or Bottom right, then **Select / edit region...**. Draw a box around a game element. Adjust it and press Enter. Each position accepts any region, regardless of the main crop.

**Select four in order...** opens the selector four times in the order above. Esc stops the sequence and keeps confirmed selections. **Visible** toggles a position without forgetting its crop. **Clear** removes it. **Hide all** and **Show configured** toggle the group.

Each row has two fixed half-width cells. A missing neighbor leaves an empty cell. An entirely empty row collapses. Each row uses at most 20% of the window height. Content fits without stretching. The whole preview moves and resizes together. Wheel zoom applies only over the main image.

## Development

GitHub Actions runs a Windows build, checks the executable hash and tests saving and restoring settings. Build.cmd creates an unsigned local build. 

## Code signing policy

RS3 PiP is an open-source project distributed through
official GitHub Releases.

We are currently preparing to apply for free code signing
through the SignPath Foundation.

Current releases are unsigned unless explicitly stated otherwise.

### Project roles

- Author and maintainer: [Fifo24](https://github.com/Fifo24)
- Code reviewer: [Fifo24](https://github.com/Fifo24)
- Release approver: [Fifo24](https://github.com/Fifo24)

### Build and release process

- All source code is publicly available on GitHub.
- Windows and macOS have separate GitHub Actions workflows.
- External contributions require maintainer review.
- Signing requests require manual approval.
- Official releases are distributed through GitHub Releases.

## Privacy policy

RS3 PiP does not collect, transmit or sell personal information.

The application does not implement:

- Telemetry or analytics
- Network communication
- User tracking
- Screenshot or video recording
- Game memory reading
- Gameplay automation

On macOS, preferences are stored locally in UserDefaults. On Windows, window preferences, zoom settings and selected regions are stored locally in:

%LOCALAPPDATA%\\RS3PiP\\window.txt

No captured game images are stored on disk.