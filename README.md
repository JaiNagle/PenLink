<div align="center">

<img src="docs/images/icon.png" width="96" alt="PenLink icon">

# PenLink

**Turn your Android phone and its stylus into a pressure-sensitive drawing tablet for Windows.**

No drivers. No account. Nothing sent to the internet. Plug in, open the app, draw.

[Download](#-download) · [Setup guide](#-setup) · [Drawing apps](#-using-it-in-your-drawing-app) · [Troubleshooting](#-troubleshooting) · [FAQ](#-faq)

![Platform: Windows 10/11](https://img.shields.io/badge/PC-Windows%2010%20%2F%2011-0078D4)
![Platform: Android 14+](https://img.shields.io/badge/phone-Android%2014%2B-3DDC84)
![Licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-blue)

</div>

---

<p align="center">
  <img src="docs/images/phone-pad.png" width="640" alt="The PenLink drawing pad on a phone, with a side rail showing the USB connection and a 2 ms ping">
</p>

## ✨ What it does

PenLink turns your phone into a drawing tablet, like a Wacom Intuos. You draw on the phone while looking at your PC screen, and Windows sees a **real pen**:

- 🖊️ **Pressure**: press harder for thicker or darker strokes
- 👆 **Hover**: the brush cursor follows the pen before it touches the screen
- 🔘 **Side button**: right-click (like a Wacom pen) or eraser, your choice
- ⚡ **Low delay over USB**: typically 2–5 ms between phone and PC
- 📶 **Wi-Fi mode**, protected by a pairing code so nobody else on the network can control your pen
- 🖥️ **Multi-monitor**: pick which screen the pad covers; the pad matches its shape, so circles stay round
- ✋ **Palm rejection**: your hand can rest on the screen; only the stylus draws
- 🤚 **Left-handed mode**, and **finger drawing** for phones without a stylus
- 🎨 **Material You design** on Android that follows your wallpaper colours

It works in **any Windows app that supports a pen (Windows Ink)**: Krita, Photoshop, Clip Studio Paint, GIMP 3, Affinity Photo and Designer, Paint, OneNote, Whiteboard, Xournal++ and many more.

## 📋 Requirements

| | Minimum | Best experience |
|---|---|---|
| **PC** | Windows 10 version 1809 or later, 64-bit | Windows 11 |
| **Phone** | Android 14 or later | A phone with a stylus, such as a Samsung Galaxy S Ultra (S Pen) |
| **Connection** | USB cable *or* the same Wi-Fi network | USB cable (lowest delay, also charges the phone) |

> **No stylus?** PenLink still works with a finger (turn on *Draw with a finger* in the phone's settings), but you won't get pressure or hover.

## 📥 Download

Get both files from the [**Releases page**](../../releases/latest):

| File | Install on |
|---|---|
| `PenLink-<version>-windows-x64.exe` | Your **PC**. A single program file; nothing else to install. |
| `PenLink-<version>-android.apk` | Your **phone** |

Each release also includes `SHA256SUMS.txt` if you want to check the downloads.

**Want automatic updates on your phone?** Add PenLink to [Obtainium](https://github.com/ImranR98/Obtainium), which installs new releases straight from GitHub:

<a href="https://apps.obtainium.imranr.dev/redirect?r=obtainium://add/https://github.com/JaiNagle/PenLink"><img src="https://raw.githubusercontent.com/ImranR98/Obtainium/main/assets/graphics/badge_obtainium.png" alt="Get it on Obtainium" height="54"></a>

## 🚀 Setup

Setting up takes about 5 minutes the first time and is instant after that.

### 1. Install on your PC

1. Download `PenLink-…-windows-x64.exe` and double-click it.
2. **If Windows shows "Windows protected your PC":** click **More info**, then **Run anyway**. This appears because PenLink isn't signed with a paid code-signing certificate; it doesn't mean anything is wrong.
3. The PenLink window opens with a short setup guide. PenLink then keeps running in the **system tray** (the icons by the clock; you may need to click **^** to see it). Click the pen icon to open the window again.

<p align="center">
  <img src="docs/images/windows-app.png" width="420" alt="The PenLink window on Windows, showing USB and Wi-Fi status, the pairing code, monitor and pressure settings">
</p>

> 💡 Tick **Start PenLink when I sign in to Windows** so it's always ready.

### 2. Install on your phone

1. Download `PenLink-…-android.apk` on the phone (or copy it across from your PC).
2. Open it. Android will ask you to allow installing apps from your browser or file manager. Tap **Settings**, turn on **Allow from this source**, go back and tap **Install**.
3. Open **PenLink**. A setup screen walks you through the rest.

<p align="center">
  <img src="docs/images/phone-setup.png" width="300" alt="The PenLink setup screen on Android, with steps to run the PC app, choose USB or Wi-Fi, and turn on USB debugging">
</p>

### 3. Connect

Choose **one** of these. You can switch at any time in the phone app's **Settings**.

<details open>
<summary><b>🔌 Option A: USB cable (recommended)</b></summary>

<br>

USB gives the lowest and steadiest delay. It uses Android's **USB debugging** feature, which you turn on once:

1. **Turn on Developer options** (one time only):
   - **Samsung:** Settings → **About phone** → **Software information** → tap **Build number** 7 times.
   - **Pixel and most other phones:** Settings → **About phone** → tap **Build number** 7 times.
   - Enter your PIN if asked. You'll see *"You are now a developer!"*
2. **Turn on USB debugging:** Settings → **Developer options** → **USB debugging** → On.
   *(The PenLink setup screen has an **Open phone settings** button that takes you there.)*
3. **Plug the phone into your PC** with a USB cable that carries data (some charge-only cables don't).
4. On the phone, tap **Allow** on *"Allow USB debugging?"*. Tick **Always allow from this computer** so it doesn't ask again.
5. **The first time only**, the PenLink window on the PC may say it needs Google's USB tools. Click **Download USB tools** (about 7 MB, from Google's official server).
6. In the phone app, choose **USB cable**. The side rail shows **USB** in colour with a ping time, such as *3 ms*, once it's connected. 🎉

</details>

<details>
<summary><b>📶 Option B: Wi-Fi</b></summary>

<br>

1. Make sure the phone and PC are on the **same network**. A PC plugged into the same router by Ethernet is fine.
2. In the phone app, choose **Wi-Fi** and type the **6-digit pairing code** shown in the PenLink window on your PC.
3. If Windows asks *"Do you want to allow public and private networks to access this app?"*, click **Allow**.
4. The phone finds the PC by itself. The side rail shows **Wi-Fi** in colour once it's connected.

**About the pairing code:** the PC only accepts pen input from a phone that knows the code, so other people on the same Wi-Fi (at work or school, for example) can't control your pen. To lock out every phone you've paired before, click **New code** in the PC window.

**If the phone keeps saying "Searching for PC":** see [Troubleshooting](#-troubleshooting). This is almost always a VPN or a network that keeps devices apart.

</details>

## 🎨 Using it in your drawing app

PenLink appears to Windows as a pen using **Windows Ink**, the standard pen system built into Windows. Most apps use it automatically. If pressure doesn't work, set the app's tablet option to Windows Ink:

| App | Setting |
|---|---|
| **Krita** | Settings → Configure Krita → Tablet settings → **Windows 8+ Pointer Input** |
| **Photoshop** | Works by default. If you've turned Windows Ink off before, remove `UseSystemStylus 0` from your `PSUserConfig.txt` |
| **Clip Studio Paint** | File → Preferences → Tablet → Tablet service: **TabletPC** |
| **GIMP 3** | Edit → Preferences → Input Devices → Pointer input API → **Windows Ink** |
| **Affinity** | Settings → Tools → Tablet API: **Windows Ink** |
| **OneNote, Whiteboard, Paint** | Works by default; pick a pen from the Draw tab |

**Tips**
- **Choose your monitor and pressure feel** in the PC window. *Soft* makes light strokes darker; *Firm* needs more pressure.
- **Right-click:** hold the S Pen side button and tap. In Krita this opens the brush palette.
- **Eraser:** in the phone app's Settings, set the side button to *Eraser*, then hold it while drawing.
- **Rest your hand on the screen** whenever you like; fingers and palms are ignored.

## ⚙️ Settings reference

### Phone app (Settings button on the side rail)

| Setting | What it does |
|---|---|
| **Connection** | USB cable or Wi-Fi. For Wi-Fi, enter the pairing code. *PC address* is optional, for networks where automatic discovery is blocked. |
| **S Pen side button** | *Right-click* (default) or *Eraser* while held |
| **Left-handed** | Flips the pad 180°, putting the side rail on the right |
| **Draw with a finger** | For phones without a stylus. No pressure or hover. |
| **Show ink on the phone** | Draws a faint copy of your strokes on the phone. The **Clear** button wipes it. |
| **Show debug info** | Shows the sample rate, pressure and tilt in the side rail |
| **Setup guide** | Reopens the first-run guide |

### PC app (click the tray icon)

| Setting | What it does |
|---|---|
| **Connect over a USB cable / Wi-Fi** | Turns each connection type on or off |
| **Pairing code / New code** | The code phones need for Wi-Fi. *New code* disconnects every phone paired before. |
| **Pad maps to** | Which monitor the pad covers |
| **Pressure** | Soft, Linear, Firm or Very firm |
| **Start PenLink when I sign in** | Starts PenLink quietly in the tray when you sign in |
| **Test the pen** | Moves the pen cursor in a small circle (hover only, never clicks) |
| **Open log folder** | Opens the log, for troubleshooting |

## 🛠 Troubleshooting

<details>
<summary><b>The PC window says "Plug in your phone…" but the phone is plugged in</b></summary>

- Make sure **USB debugging** is on (see [Option A](#3-connect)).
- Try another cable or USB port. Many cheap cables only charge.
- Unlock the phone and look for an *"Allow USB debugging?"* prompt. If you tapped *Deny* earlier: Developer options → **Revoke USB debugging authorisations**, then unplug and plug in again.
- On some phones, change the USB mode in the notification shade from *Charging only* to *File transfer*.

</details>

<details>
<summary><b>The PC window says "Phone found. Open PenLink on your phone."</b></summary>

Open the PenLink app on the phone and make sure **USB cable** is selected in its Settings.

</details>

<details>
<summary><b>Wi-Fi: the phone keeps saying "Searching for PC"</b></summary>

Something is stopping the phone and PC from seeing each other:

- **A VPN on the PC** (NordVPN, ExpressVPN, ProtonVPN, Surfshark, etc.) often blocks local-network traffic. Turn on its *"allow LAN"* or *"local network discovery"* option, or pause the VPN.
- **Guest, hotel, school or office Wi-Fi** often keeps devices apart ("client isolation"). Use USB, or a phone hotspot that the PC joins.
- **Different networks:** the phone may be on 5G/mobile data, or on a separate guest network.
- **Windows Firewall:** if you clicked *Cancel* on the firewall prompt, go to Windows Security → Firewall & network protection → **Allow an app through firewall** and tick PenLink.
- Still stuck? Type the PC's IP address in the phone's Settings under **PC address**. To find it, run `ipconfig` on the PC and look for the "IPv4 Address" under your Wi-Fi or Ethernet adapter.

</details>

<details>
<summary><b>Wi-Fi: the phone says "Wrong pairing code"</b></summary>

Re-type the 6-digit code shown in the PenLink window on the PC. If someone clicked **New code**, every phone needs the new one.

</details>

<details>
<summary><b>The pen moves but there's no pressure</b></summary>

Set your drawing app to **Windows Ink**; see [the table above](#-using-it-in-your-drawing-app). A few older apps only support the *WinTab* system and won't get pressure from PenLink yet.

</details>

<details>
<summary><b>The cursor is on the wrong monitor, or circles come out as ovals</b></summary>

Choose the right screen under **Pad maps to** in the PC window. The phone's pad changes shape to match.

</details>

<details>
<summary><b>The phone's screen turns off, or swiping from the edge goes Back</b></summary>

PenLink keeps the screen on while it's open and asks Android to ignore edge swipes over the pad (Android limits how much of the edge an app can claim). If the system bars appear, they hide again by themselves.

</details>

<details>
<summary><b>Something else</b></summary>

Open the PC window → **Open log folder** and look at `penlink.log`. Please attach it when you [report a problem](../../issues/new/choose).

</details>

## ❓ FAQ

**Is it safe? Does it collect data?**
PenLink sends nothing to the internet and has no accounts, ads or analytics. The phone talks only to your PC. The PC app contacts the internet only if you click **Download USB tools**, and then only Google's official Android download server. On Wi-Fi, the pairing code stops other devices on your network from controlling your pen.

**How much delay is there?**
Over USB, the round trip is typically 2–5 ms. You can see it live in the phone's side rail. Wi-Fi is usually a little higher and less steady, depending on your network.

**Does it work on Mac or Linux?**
Not yet. The PC app uses a Windows-only feature to create the pen.

**Does it work with iPhone?**
No. PenLink is Android only.

**Does my phone need to be a Samsung?**
No. Any Android 14+ phone works. Phones with an active stylus (Samsung S Pen and similar) give you pressure and hover; with any other phone, turn on *Draw with a finger*.

**Can I see the PC screen on my phone, like a Cintiq?**
Not yet. PenLink works like a Wacom Intuos: you draw on the phone and look at the monitor. Screen mirroring is planned.

**Does it drain the battery?**
Over USB the phone charges while you draw. On Wi-Fi, battery use is mostly the screen staying on, much like reading or watching a video.

**Is USB debugging safe to leave on?**
It lets a computer you've approved control the phone over USB. Only tap **Allow** for your own PC. You can turn USB debugging off whenever you're not using PenLink over USB.

## 🗑 Uninstalling

- **Phone:** uninstall PenLink like any other app.
- **PC:** untick *Start PenLink when I sign in to Windows*, exit PenLink from the tray icon, then delete the `.exe`. To remove its settings and log as well, delete these two folders:
  - `%APPDATA%\PenLink`
  - `%LOCALAPPDATA%\PenLink` (this also holds the USB tools, if PenLink downloaded them)

## 🧑‍💻 For developers

### How it works

```
┌──────────── Phone (Kotlin) ────────────┐            ┌──────────── PC (C# / .NET 8) ─────────────┐
│ S Pen MotionEvents, read unbuffered     │  USB: TCP  │ Receives samples → maps to the monitor →  │
│ (position, pressure, tilt, hover,       │ ─────────► │ InjectSyntheticPointerInput(PT_PEN)        │
│ buttons, including historical samples)  │  via adb   │ = a real Windows Ink pen                   │
│                                          │  reverse   │                                            │
│                                          │  Wi-Fi:    │                                            │
│                                          │  UDP with  │                                            │
│                                          │  HMAC tag  │                                            │
└──────────────────────────────────────────┘            └────────────────────────────────────────────┘
```

- **Phone:** reads every stylus sample at full rate (`requestUnbufferedDispatch`), including the historical samples batched into each event, and sends 32-byte packets.
- **USB:** the PC runs `adb reverse tcp:47800 tcp:47800`, so the phone connects to its own `localhost` and the traffic goes over the cable.
- **Wi-Fi:** UDP with broadcast discovery. Every datagram carries an HMAC-SHA256 tag derived from the pairing code and a per-session nonce.
- **PC:** the [Synthetic Pointer Injection API](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-injectsyntheticpointerinput) creates a pen device without a kernel driver. If the link drops, the pen is lifted automatically.

The wire format is documented in [protocol.md](protocol.md).

### Project layout

```
android/            Phone app: Kotlin, Jetpack Compose, Material 3 Expressive
  app/src/main/java/com/penlink/
    PadView.kt        reads the stylus and builds packets
    Links.kt          USB (TCP) and Wi-Fi (UDP + pairing) connections
    MainActivity.kt   pad screen and side rail
    SettingsActivity.kt, SetupActivity.kt, ui/   Compose screens and components
windows/PenLink/    PC app: C#, .NET 8, WinForms
    PenInjector.cs    Windows pen injection
    Receivers.cs      USB and Wi-Fi listeners
    AdbBridge.cs      keeps `adb reverse` set up; downloads platform-tools on request
    MainWindow.cs, TrayApp.cs   UI
tools/              fake_phone.py (tests Wi-Fi without a phone), make_icon.py
protocol.md         wire format and pairing
release.ps1         builds and checks both apps, writes dist/
```

### Build from source

You need the **.NET 8 SDK**, **JDK 17+** and the **Android SDK** (Android Studio installs it).

```powershell
# Windows app: build and run its self-test
cd windows\PenLink
dotnet build -c Release
.\bin\Release\net8.0-windows10.0.19041.0\win-x64\PenLink.exe --selftest
```

```powershell
# Android app: unit tests, lint, and a debug APK
cd android
.\gradlew.bat testDebugUnitTest lintRelease assembleDebug
adb install -r app\build\outputs\apk\debug\app-debug.apk
```

```powershell
# Both release files into dist\ (see RELEASING.md for signing)
powershell -ExecutionPolicy Bypass -File release.ps1
```

To test the PC's Wi-Fi side without a phone: `python tools/fake_phone.py <pairing code>`. It only hovers, so it never clicks anything.

### Contributing

Bug reports and pull requests are welcome. Please:
- Open an issue before starting a large change.
- Keep `protocol.md` and both apps' test vectors in step if you change the wire format.
- Run `release.ps1` (or the commands above) before sending a pull request. CI runs the same checks.

## 📄 Licence

PenLink is free software: you can redistribute it and/or modify it under the terms of the **GNU General Public License, version 3** (or, at your option, any later version), as published by the Free Software Foundation. It comes with **no warranty**. See [LICENSE](LICENSE) for the full text.

PenLink's Android app uses Jetpack Compose, Material 3 and other AndroidX libraries (Apache License 2.0). When you click *Download USB tools*, the PC app downloads Google's [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools), which come under Google's own terms.
