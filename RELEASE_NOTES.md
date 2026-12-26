# UDP 2ool — Release Notes (`v2.0.0.16`)

**Release Date:** 2026-12-26  
**Platform:** Windows 10 / 11 (x64, standalone single-file portable executable — no install required)  
**Created by:** Nikos Georgousis · **Hand Water Pump**  
**Repository:** [https://github.com/limbo666/UDP2ool](https://github.com/limbo666/UDP2ool)

---

## Package Contents

Extract this ZIP into any writable folder and run **`UDP2ool.exe`**:

- `UDP2ool.exe` — Self-contained Windows x64 executable (`v2.0.0.16`, embedded icon, logo, and 4 alert sounds)
- `README.md` — Project overview, features, and screenshots
- `HOW_TO_GUIDE.md` — Step-by-step usage & troubleshooting guide
- `RELEASE_NOTES.md` — This release summary

On first launch, **UDP 2ool** automatically creates clean, sanitized portable JSON files right beside `UDP2ool.exe`:
- `settings.json`
- `profiles\default-device.json`

---

## Highlights in `v2.0.0.16`

### Networking & Protocols
- **Specific IP, Global Broadcast (`255.255.255.255`), and Per-NIC Subnet Broadcast** modes with zero-shift layout switching.
- **Linked or Separate TX / RX Ports** (`1–65535`) with a clear **Use separate RX port** toggle and smooth repaint.
- **Text / Escape Sequences** (`\r`, `\n`, `\t`, `\0`, `\\`, `\xNN`) and **HEX** payload modes, plus optional **Head (prefix)** and **Tail (suffix)** with live wire preview and byte count.
- **Per-Profile Send History** — keeps up to 30 recent unique messages with **`↑` / `↓`** recall (preserving unsent draft), live autocomplete suggestions, and an inline **`▾`** dropdown menu with **Clear History**.

### Monitoring, Alerts & Automation
- **Dockable / Detachable Log with Magnetic Snapping** — snaps flush to the main window and screen edges (hold `Alt` to bypass).
- **Dedicated `Dir` (`RX` / `TX`) Column**, full millisecond timestamps, **`Show Sent (TX)`** toggle, **`Hide Empty`** 0-byte packet filter, live search filter, and right-click copy.
- **Last RX Preview Strip** — shown automatically when the log is hidden, highlighting the latest packet with a rule color accent and configurable hold countdown bar.
- **RX Match Rules** — match by text (`Contains`, `StartsWith`, `EndsWith`, `Exact`), `HEX Contains`, or `Regex` to trigger sounds, auto-closing popup toasts, automatic UDP replies, and row highlights.
- **4 Embedded Notification Sounds** — **Chime**, **Soft Pop**, **Ping**, and **Two-Tone Alert** (plus Windows default beep or custom `.wav` files), selectable globally in **Options → Alerts & Sound** or per rule, with **Test** preview buttons.

### Interface & Portability
- **Compact Buttons Mode** — tiny **`⊞`** switch button on the main window (and **`Full`** switch inside Buttons Mode), or launch directly via CLI:
  ```powershell
  UDP2ool.exe --buttons
  UDP2ool.exe --buttons --profile "Lab Relay Controller"
  ```
  Shares the exact same profile JSON and supports adding, editing, and deleting buttons directly.
- **5 Custom Color Themes** (`Combined Signature`, `Navy & Ochre`, `Moss & Brick`, `Sage & Stone`, `Olive & Taupe`) with **Light**, **Dark**, and **Follow Windows** modes and live preview.
- **New UDP 2ool Logo & Windows DIB `.ico`**, larger friendly **About** screen with GitHub link and credits, and helpful tooltips across all controls.
- **Automatic `2.x.x.build` Versioning** — increments `build.number` on every build.
- **Sanitized Portable JSON Storage** — safe filenames, range clamping, atomic writes, and `.bak` recovery on corrupt files.

---

## Credits

- **Created by:** Nikos Georgousis
- **Hand Water Pump**
- **Alert Sounds:** Free notification sounds from [Pixabay](https://pixabay.com/sound-effects/)
- **Source & Updates:** [https://github.com/limbo666/UDP2ool](https://github.com/limbo666/UDP2ool)
