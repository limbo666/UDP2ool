<p align="center">
  <img src="Assets/logo.png" alt="UDP 2ool Logo" width="180" />
</p>

<h1 align="center">UDP 2ool</h1>

<p align="center">
  A clean, portable Windows desktop utility for sending, monitoring, and automating custom UDP messages.<br/>
  <strong>Created by Nikos Georgousis · Hand Water Pump</strong>
</p>

---

## Overview

**UDP 2ool** helps you talk to network devices, microcontrollers, media gear, and custom software that communicate over UDP. Send test messages, attach optional prefix/suffix bytes, trigger one-click programmable buttons, watch incoming replies in real time, and react automatically with sounds, popups, highlights, or auto-replies — all saved in clean, portable JSON files right beside the executable.

## Screenshots

| Main Control Window (Light) | Incoming Messages Log (`RX` / `TX`) |
| :---: | :---: |
| <img src="Assets/screenshots/main-light.png" alt="UDP 2ool Main Window (Light Theme)" width="360" /> | <img src="Assets/screenshots/rx-log-light.png" alt="UDP 2ool Incoming Messages Log" width="460" /> |

| Dark Mode & Last RX Preview Strip | Compact Buttons Mode (`--buttons`) |
| :---: | :---: |
| <img src="Assets/screenshots/main-dark-last-rx.png" alt="UDP 2ool Dark Mode with Last RX Strip" width="360" /> | <img src="Assets/screenshots/buttons-mode.png" alt="UDP 2ool Compact Buttons Mode" width="320" /> |

| About UDP 2ool |
| :---: |
| <img src="Assets/screenshots/about.png" alt="About UDP 2ool" width="380" /> |

## Key Features

- **Target Any Device or Broadcast** — Send to a **Specific IP**, **Global Broadcast** (`255.255.255.255`), or **Subnet Broadcast** (auto-detected per active IPv4 network adapter).
- **Linked or Separate Ports** — Send and listen on the same port by default, or tick **Use separate RX port** for independent TX and RX ports (`1–65535`).
- **Live Receiver Heartbeat** — Clear status pill (`Listening :5000` / `Stopped`) that pulses while active and flashes whenever a packet arrives.
- **Text / Escapes & HEX Support** — Send and view UTF-8 text with escape sequences (`\r`, `\n`, `\t`, `\0`, `\\`, `\xNN`) or raw HEX bytes (e.g., `AA 55 01 FF`).
- **Send History & Quick Suggestions** — Per-profile history of up to 30 recent sent messages with **`↑` / `↓`** recall, live autocomplete suggestions as you type, and an inline **`▾`** dropdown menu (with **Clear History**).
- **Optional Head & Tail** — Automatically prepend a **Head (prefix)** and/or append a **Tail (suffix)** to sent packets, with a live wire preview and byte count.
- **Dynamic Quick Buttons** — Create, edit, color-code, and reorder programmable buttons that either follow the active target or override with their own IP and port.
- **RX Match Rules & Actions** — Match incoming packets by text (`Contains`, `StartsWith`, `EndsWith`, `Exact`), `HEX Contains`, or `Regex`, then automatically:
  - Play the Windows default beep, one of 4 built-in notification sounds (**Chime**, **Soft Pop**, **Ping**, **Two-Tone Alert** — free sounds from Pixabay), or a custom `.wav` file
  - Show an auto-closing popup toast
  - Send an automatic UDP reply back to the sender
  - Highlight the row in the log
- **Dockable / Detachable Log with Magnetic Snapping** — Keep the log beside the controls or pop it out into a separate window that snaps smoothly to **UDP 2ool** and screen edges (hold `Alt` to bypass snapping).
  - Dedicated **Dir** (`RX` / `TX`) column
  - **Show Sent (TX)** toggle to focus strictly on received packets
  - **Hide Empty** filter to ignore 0-byte empty UDP packets (log + Last RX strip)
  - Toggleable millisecond timestamps, `Text + HEX` / `Text Only` / `HEX Only` view, live filter, and right-click copy
- **Last RX Preview Strip** — When the log is hidden, a compact strip at the bottom of the main window flashes and holds the latest received packet for a configurable duration (`Last RX Strip Hold`).
- **Compact Buttons Mode (`--buttons`)** — Switch between the full control window and a tiny remote-control pad showing only your programmable buttons + a short live receiver line below them (still fully editable and sharing the exact same profile JSON!). Launch directly into it with `UDP2ool.exe --buttons` (optionally `--profile "Device Name"`).
- **5 Custom Color Themes (Light / Dark / Follow Windows)** — `Combined Signature`, `Navy & Ochre`, `Moss & Brick`, `Sage & Stone`, and `Olive & Taupe`, with live preview inside Options.
- **Portable Sanitized JSON** — Stores `settings.json` and `profiles\*.json` right beside `UDP2ool.exe` with schema validation, safe filenames, port/bounds clamping, atomic writes, and `.bak` recovery on corrupt files.

## Quick Start

### Run Portable Executable
1. Download or build `UDP2ool.exe`.
2. Place it in any writable folder you prefer.
3. Double-click **`UDP2ool.exe`** — no installation required. On first launch it creates `settings.json` and `profiles\default-device.json` right beside it.

### Launch Directly in Buttons Mode (Command-Line Arguments)
Create a desktop shortcut or run from a terminal:

```powershell
# Start directly in compact Buttons Mode (uses last active profile)
UDP2ool.exe --buttons

# Short / Windows-style switches also work:
UDP2ool.exe -b
UDP2ool.exe /buttons

# Start straight in Buttons Mode with a specific saved profile
UDP2ool.exe --buttons --profile "Lab Relay Controller"
```

### Build From Source
Requires the **.NET 11 Windows Desktop SDK** (or compatible SDK with WinForms targeting).

```powershell
# Compile Release build (auto-bumps 2.0.0.<build>)
dotnet build UDP2ool.csproj -c Release

# Publish standalone single-file portable UDP2ool.exe
dotnet publish UDP2ool.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o publish
```

## Versioning

UDP 2ool uses automatic **`2.x.x.build`** versioning powered by [`build.number`](build.number) and an MSBuild target in [`UDP2ool.csproj`](UDP2ool.csproj). Every build increments the fourth digit automatically and updates the executable metadata, status bar link, and About screen.

## Documentation

- **[How-To Guide](HOW_TO_GUIDE.md)** — step-by-step walkthroughs on ports, HEX & escape sequences, Send History, Quick Buttons, Buttons Mode, RX Match Rules, profiles, and troubleshooting.
- **[Release Notes (`v2.0.0.16`)](RELEASE_NOTES.md)** — latest release highlights, package contents, and credits.

## Project Structure

```text
UDP2ool/
├── Assets/               # High-res logo.png, multi-size DIB udp2ool.ico, Sounds/, screenshots/
├── Forms/                # MainForm, RxLogControl/Form, OptionsForm, AboutForm, dialogs, ToastForm
├── Models/               # AppSettings, DeviceProfile, MacroButton, MatchRule, PacketEntry
├── Services/             # UdpEngine, PayloadCodec, RuleMatcher, JsonStorage, ThemeManager, UiMetrics, WindowSnapHelper, AlertService, AppInfo
├── build.number          # Auto-incremented build counter (2.0.0.build)
├── UDP2ool.csproj        # Project & automatic versioning configuration
├── README.md
├── HOW_TO_GUIDE.md
└── RELEASE_NOTES.md
```

## Credits

- **Created by:** Nikos Georgousis
- **Hand Water Pump**
- **Alert Sounds:** Free notification sounds from [Pixabay](https://pixabay.com/sound-effects/)
- **Repository:** [https://github.com/limbo666/UDP2ool](https://github.com/limbo666/UDP2ool)
