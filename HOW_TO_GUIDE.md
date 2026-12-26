# UDP 2ool — How-To Guide

This guide walks through every part of **UDP 2ool** step by step, from sending your first test packet to automating replies and saving device profiles.

---

## 1. First Launch & Quick Loopback Test

When you open **`UDP2ool.exe`**, it automatically:
- Starts listening on **`127.0.0.1` / port `5000`** (green **`Listening :5000`** pill in the top bar)
- Opens the **Incoming Messages** log right beside the main control window
- Creates `settings.json` and `profiles\default-device.json` in the same folder as the `.exe`

To test that everything works right away:
1. Leave **Target IP** as `127.0.0.1` and **Port** as `5000`.
2. Type `HELLO` in the message box and press **`Enter`** (or click **`Send`**).
3. You should see **two rows** in the log:
   - **`TX`** — your outgoing packet (`HELLO\r\n` if Tail is checked)
   - **`RX`** — the same packet received back by the listener
4. Watch the status pill dot flash brighter on receive, and check the **`TX | RX`** counter in the bottom bar. *(Click the counter anytime to reset it to `0`.)*

![UDP 2ool Main Control Window](Assets/screenshots/main-light.png)

---

## 2. Choosing Your Target IP & Broadcast Mode

Use the three segmented buttons inside **Network Target**:

| Mode | When to use |
|------|-------------|
| **Specific IP** | Send directly to one device (e.g., `192.168.1.50` or `127.0.0.1`). |
| **Broadcast** | Send to `255.255.255.255` (all listening devices on the local network segment). |
| **Subnet** | Pick a directed subnet broadcast address detected from your active network adapters (e.g., `192.168.1.255`). |

---

## 3. Linked vs. Separate TX & RX Ports

- **Default (Linked):** When **Use separate RX port** is **unchecked**, you see a single **Port** field — UDP 2ool sends to and listens on that port.
- **Independent:** Check **Use separate RX port** to reveal **TX Port** and **RX Port** side by side. Changing **RX Port** automatically restarts the listener on the new port if it is currently running.
- Use **Start Listening** / **Stop Listening** to pause or resume receiving at any time.

---

## 4. Text / Escape Sequences, HEX, Head & Tail

Switch between formats using the **Text / Esc** and **HEX** buttons in **Send Message**:

### Text / Esc Mode
Send readable UTF-8 text plus special control bytes:

| Escape | Byte | Meaning |
|--------|------|---------|
| `\r` | `0x0D` | Carriage return |
| `\n` | `0x0A` | Line feed / newline |
| `\t` | `0x09` | Tab |
| `\0` | `0x00` | Null byte |
| `\\` | `0x5C` | Literal backslash |
| `\xNN` | `0xNN` | Any single hex byte (e.g., `\x02`, `\xFF`) |

### HEX Mode
Send raw binary bytes separated by spaces, commas, colons, hyphens, or `0x` prefixes:
```text
AA 55 01 FF
02,0B,55,45,42
0x0D 0x0A
```

### Head (Prefix) & Tail (Suffix)
- Tick **Head (prefix)** to automatically prepend text/bytes in front of every sent message.
- Tick **Tail (suffix)** to automatically append text/bytes to the end (for example, `\r\n` or `0D 0A`).
- Watch the **Wire:** preview line and byte counter below the Send box to verify the exact bytes before sending.

### Send History & Quick Suggestions
Every non-empty message you send from the main box is saved automatically (up to 30 recent unique items per profile):
- Press **`↑`** / **`↓`** inside the Send box to cycle backward and forward through previous commands (your unsent draft is preserved!).
- Start typing to see matching **autocomplete suggestions**.
- Click the **`▾`** arrow inside the right side of the Send box to pick from the recent list or choose **Clear History**.

---

## 5. Programmable Quick Buttons

Use **Quick Buttons** to store frequently sent commands:

- **Add a button:** Click **`+ Add Button`** (or go to **Options → Buttons → Add...**).
- **Edit or delete:** Right-click any button tile and choose **Edit Button...** or **Delete Button**.
- **Reorder:** Open **Options → Buttons** and use **Move Up** / **Move Down**.
- **Per-button options:**
  - **Label & Color** — pick a friendly name and color bar (`Accent`, `OK`, `Warning`, `Error`, `Neutral`).
  - **Format** — `Text / Esc` or `HEX`.
  - **Attach active Head / Tail** — disable if a button sends a standalone raw frame.
  - **Target** — leave **Use main window target IP & TX port** checked, or uncheck it to target a fixed IP and port (for example, a dedicated `Discover` broadcast button).

### Compact Buttons Mode (Remote-Control Pad)
Need a tiny window with **only** your buttons and a short live receiver line below them?
- Click the small **`⊞`** button in the top bar of the main window to switch straight into **Buttons Mode** (click **`Full`** inside Buttons Mode to return).
- You can still **add, right-click edit, or delete** buttons directly in Buttons Mode — everything shares the exact same profile JSON as the main window.
- To launch straight into Buttons Mode from a desktop shortcut or script:
  ```powershell
  UDP2ool.exe --buttons
  UDP2ool.exe --buttons --profile "Lab Relay Controller"
  ```
  *(Also accepts `-b`, `/buttons`, `-p`, `/profile`, or `--profile=<name>`.)*

![UDP 2ool Compact Buttons Mode](Assets/screenshots/buttons-mode.png)

---

## 6. Incoming Messages Log & Last RX Strip

### Log Controls
- **Timestamps** — show or hide the millisecond timestamp column.
- **Show Sent (TX)** *(bottom bar)* — uncheck to hide outgoing `TX` packets and focus solely on received `RX` messages.
- **Hide Empty** *(bottom bar)* — check to hide empty 0-byte UDP packets from both the log and the Last RX strip so only packets with actual data appear.
- **Sound / Popup** — quick global toggles to alert on *every* incoming packet (you can also leave these off and trigger alerts only from specific Match Rules).
- **View Mode** — switch between `Text + HEX`, `Text Only`, or `HEX Only`.
- **Filter** — type any text, HEX byte, IP/port, `RX`/`TX`, or rule name to narrow visible rows.
- **Right-click any row** — copy just the Payload Text, Payload HEX, or the full row.
- **Clear** — wipes the visible log list.

### Docked vs. Detached & Magnetic Snapping
- Click **`Dock`** / **`Detach`** inside the log toolbar to switch between a single wide window and two separate windows.
- In detached mode, drag either window close to the other (or close to a screen edge) and it **magnetically snaps** flush. Hold **`Alt`** while dragging if you want free positioning without snapping.
- Click **`Hide Log`** / **`Show Log`** in the top bar anytime — UDP 2ool remembers whether you preferred docked or detached.

### Last RX Preview Strip
When the log is hidden, a compact strip appears at the bottom of the main window:
- Whenever a packet arrives, it highlights with the matched rule's color, displays the sender, timestamp, and payload, and holds for **`Last RX Strip Hold (sec)`** (configurable in **Options → Alerts & Sound**).
- Hover over it to see both Text and HEX details; click it to reopen the full log.

![UDP 2ool Incoming Messages Log](Assets/screenshots/rx-log-light.png)

![UDP 2ool Dark Mode with Last RX Strip](Assets/screenshots/main-dark-last-rx.png)

---

## 7. RX Match Rules (Actions & Auto-Reply)

Open **Options → RX Match Rules → Add...** to react automatically when a matching packet arrives:

- **Match Modes:** `Contains Text`, `Starts With`, `Ends With`, `Exact Match`, `HEX Contains`, or `Regex`.
- **Actions (combine any):**
  - **Play alert sound** — pick from the Windows default beep, 4 embedded sounds (**Chime**, **Soft Pop**, **Ping**, **Two-Tone Alert**), or a custom `.wav` file (with a **Test** preview button).
  - **Show auto-closing popup toast** — displays a non-intrusive notification in the bottom-right corner that closes automatically (click to dismiss early).
  - **Send auto-reply back to sender** — replies directly to the source IP and port using Text/Esc or HEX.
  - **Row Highlight** — tints matching rows in the log and the Last RX strip.

---

## 8. Profiles & Portable Sanitized JSON

Every device you work with can have its own profile (IP, ports, Head/Tail, format, Quick Buttons, and RX Match Rules):

- **Quick switch:** Use the **Profile** dropdown at the top of the main window.
- **Quick save:** Click **`Save`** beside the dropdown (settings and profiles also auto-save on exit).
- **Manage:** Click **`Manage`** (or **Options → Profiles & JSON**) to **New**, **Rename**, **Duplicate**, **Delete**, **Export...**, or **Import...** profile JSON files.
- **Portable storage:** Everything lives right beside `UDP2ool.exe`:
  - `settings.json` — global preferences, theme, alert timers, and window positions.
  - `profiles\<safe-name>.json` — one sanitized JSON file per profile.
- **Sanitization:** Filenames are slugified safely, ports/timers are range-clamped, writes are atomic (`.tmp` → replace), and corrupt files are automatically backed up to `.bak` so the app always recovers cleanly.

---

## 9. Themes & Appearance

Open **Options → General & Theme** to preview and switch live between:
- **5 palettes:** `Combined Signature`, `Navy & Ochre`, `Moss & Brick`, `Sage & Stone`, and `Olive & Taupe`
- **3 modes:** `Light`, `Dark`, or `Follow Windows`

---

## 10. Troubleshooting Tips

- **Not receiving packets from another PC/device?**
  - Allow `UDP2ool.exe` through **Windows Defender Firewall** on your Private network profile.
  - Verify the sender is targeting your PC's IPv4 address and the exact **RX Port** shown in the green **`Listening :PORT`** pill.
- **Port already in use?**
  - Another program is bound exclusively to that UDP port. Pick a different RX Port or close the conflicting app.
- **Broadcast packets not arriving?**
  - Make sure both devices are on the same subnet (broadcast does not cross routers), or try **Subnet** mode to target your specific adapter's broadcast address.
- **Unexpected behavior after moving between computers?**
  - Copy the folder containing `UDP2ool.exe`, `settings.json`, and `profiles\` together. Click **`Open Folder`** in **Options → Profiles & JSON** or the **About** screen to jump straight there.

---

**Created by Nikos Georgousis · Hand Water Pump**  
Version `2.0.0.16` · See [Release Notes](RELEASE_NOTES.md) · Alert sounds courtesy of [Pixabay](https://pixabay.com/sound-effects/) (free sounds)  
Repository: [https://github.com/limbo666/UDP2ool](https://github.com/limbo666/UDP2ool)
