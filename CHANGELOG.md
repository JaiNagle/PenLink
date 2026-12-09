# Changelog

## 1.0.1

- **Phone app:** new app ID `io.github.jainagle.penlink`, ready for app stores. Android treats this as a different app, so if you installed 1.0.0, uninstall it first. Your settings start fresh.
- No change to how PenLink works. The PC app is unchanged apart from its version number.

## 1.0.0

First public release.

**Phone app**
- Pressure, hover and the S Pen side button (as right-click or eraser) sent to the PC; fingers and palms are ignored
- Optional finger drawing for phones without a stylus
- USB connection (lowest delay) and Wi-Fi connection with automatic discovery
- Wi-Fi pairing code: only a phone with the code shown on the PC can control the pen
- First-run setup guide, side rail with connection status, optional debug readout
- Material 3 Expressive design with Material You colours; themed app icon
- Left-handed mode

**Windows app**
- Injects a real Windows Ink pen, with no driver to install
- Status window with connection help, pairing code, monitor choice, pressure curves and "start with Windows"
- Downloads Google's USB tools (adb) on request if they are missing
- Lifts the pen automatically if the connection drops
- Log file for troubleshooting (`%LOCALAPPDATA%\PenLink\penlink.log`)
- Single self-contained exe
