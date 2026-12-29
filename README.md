# Magenta MGX1000

**Your MGX1000 panel, in any aircraft.**

A system-tray app for the **MOZA MGX1000 Instrument Panel** (`VID 0x346E`, `PID 0x1304`) in **Microsoft Flight Simulator 2024** and MSFS 2020. It maps the panel’s 73 buttons, softkeys and encoders in any aircraft, not only the G1000 types MOZA Cockpit supports.

It needs no MobiFlight and has no main window. Glassout or native MSFS pop-outs keep handling the screen, and MOZA Cockpit can stay running for your other MOZA hardware (such as the AB6 FFB stick) and the panel backlighting. It sends no telemetry, and the log stays on your PC at `%LOCALAPPDATA%\MagentaMGX1000\bridge.log`.

[Download the latest release](https://github.com/flyingsotong/magenta-mgx1000/releases/latest) · [Flightsim.to](https://flightsim.to/addon/123729/magenta-mgx1000) · [Tip jar](https://magentadebrief.com/donate/)

Windows 10/11, self-contained, no installer and no .NET runtime required.

![Magenta MGX1000](docs/hero-og.png)

Screenshots and the FAQ live at [magentadebrief.com/magenta-mgx1000](https://magentadebrief.com/magenta-mgx1000/). The panel itself was reviewed on Magenta Debrief: [Moza MGX1000 review](https://magentadebrief.com/moza-mgx1000-review/).

## Features

- **Press-and-hold `MENU` to switch the G1000 between PFD and MFD** — hold `MENU` for about 0.7 s on a single MGX1000 bezel to flip all softkeys, FMS knobs, nav buttons, and RANGE/PAN between **PFD** and **MFD**, while shared aircraft controls (AP, COM/NAV, HDG, ALT, BARO) keep working uninterrupted. A small zero-focus dark/magenta HUD pill flashes `G1000 PFD` or `G1000 MFD` for about 1.4 s without stealing focus from MSFS, and hovering over the tray icon (or right-clicking it) always shows the current `(PFD)` / `(MFD)` target if you miss the flash. A real G1000 has no long-press on `MENU`, so the gesture never conflicts with real-world avionics muscle memory.
- **Silent system-tray app** — lives in the notification area with a status icon (bright magenta when both MGX1000 and MSFS are connected, dim magenta when waiting for MSFS, grey when disconnected).
- **Direct shared USB HID** — reads all 73 buttons, softkeys, concentric encoders, and the 7-way joystick directly without exclusive locking, so MOZA Cockpit can remain open for other devices.
- **Automatic aircraft detection** — polls `TITLE` and `ATC MODEL` over SimConnect and switches profiles automatically when you load a new aircraft.
- **Plain JSON profiles with hot-reload** — edit any `.json` file in `profiles/` and it reloads immediately while you fly, no restart needed.
- **Built-in universal helpers** — COM1/COM2 and NAV1/NAV2 bank toggling (native cyan-box sync on G1000 NXi, bank toggle on universal/G3X/steam), universal magnetic heading sync (`HDG` push), altitude sync (`ALT` push), and an optional zero-focus HUD mode pill.
- **One-click 15 KB WASM gauge module** — embedded right inside the app for `H:` bezel events (G1000 NXi, G3X Touch, GNS 530). Full 72-line C++ source is included in [`wasm/MagentaBridgeModule.cpp`](wasm/MagentaBridgeModule.cpp).

![Magenta MGX1000 System Tray and HUD Pill](docs/tray-preview.png)

## Quick start

1. **In MOZA Cockpit:** Turn **Button Forwarding OFF** for the MGX1000 so MOZA Cockpit doesn't double-fire inputs alongside Magenta MGX1000. *(You can leave MOZA Cockpit running for other MOZA gear and backlighting.)*
2. **Download and run:** Download the [latest release](https://github.com/flyingsotong/magenta-mgx1000/releases/latest), unzip it and launch **`MagentaMGX1000.exe`**. *(Windows SmartScreen may show a prompt because the binary is unsigned — click **More info → Run anyway**.)*
3. **Install the WASM gauge module (optional, recommended for G1000 / G3X / GNS 530):**
   - Right-click the magenta tray icon → **WASM Gauge Module → Install WASM Module**.
   - If your MSFS Community folder is in a custom location (e.g. Addons Linker), use **Choose MSFS Community Folder...** first.
   - Restart MSFS once after installing the WASM module. *(Standard SimConnect `K:` events — autopilot, COM/NAV radios, HDG, ALT, BARO, CRS, lights — work even without the WASM module.)*

Optional: Right-click the tray icon → **Start with Windows** to have it run quietly on login.

## Coexisting with MOZA Cockpit

You do **not** need to uninstall or close MOZA Cockpit — Magenta MGX1000 is designed to run alongside it cleanly:

- **Shared read-only HID:** Opens the MGX1000 game-controller interface (`MI_02`) with `FILE_SHARE_READ | FILE_SHARE_WRITE` (never exclusively).
- **Serial and backlighting untouched:** Never touches the MGX1000 USB serial port (`COM4`), so MOZA Cockpit keeps full control of backlighting, firmware updates, and telemetry.
- **Other MOZA hardware unaffected:** Your AB6 / AB9 FFB stick, throttles, and pedals continue running through MOZA Cockpit normally, and Glassout / DisplayLink handles the MGX1000 screen as usual.
- **To prevent double-firing inputs:** Keep **Button Forwarding OFF** for the MGX1000 in MOZA Cockpit, and leave the `MOZA MGX1000 Instrument Panel` unbound in MSFS's own Controls menu.

## Included profiles

Profiles live in `profiles/` beside the executable and inherit from `00-universal.json`:

| File | Profile | Auto-Matches | Highlights |
| --- | --- | --- | --- |
| `00-universal.json` | **Universal Default** | Fallback for any aircraft | Full AP strip, COM1/2 & NAV1/2 tuning/swap, HDG + Sync, ALT + Sync, BARO, CRS, and 12 bottom softkeys mapped as a GA switch panel (CDI, QNH, Pitot, Lights, Parking Brake, Flaps, Avionics). |
| `10-g1000.json` | **G1000 NXi** | C172 G1000, DA40/DA62, Bonanza G36, Baron G58, Caravan, Kodiak, SR22 | Full G1000 bezel softkeys, FMS knob, Direct-To/MENU/FPL/PROC/CLR/ENT, RANGE/PAN joystick. Long-press `MENU` toggles PFD ↔ MFD; long-press `CLR` returns to default page. |
| `20-g3x.json` | **G3X Touch** | JMB VL-3, Aeroprakt Vixxen, Sting S4, XCub, NXCub, Shock Ultra | Inherits universal AP/radios/HDG/ALT/BARO/switch-panel softkeys; maps RANGE to G3X `Zoom Map`, FMS Outer to `Select Page`, ENT/FMS Push to G3X knob push, plus Direct-To/MENU/Back/NRST. |
| `25-g3x-classic.json` | **G3X Classic (GDU 370)** | Pipistrel Virus SW 121 | Maps legacy non-touch G3X MFD range zoom, Direct-To, MENU, FPL, NRST, CLR, ENT, FMS knob, pan joystick, PFD/MFD softkeys 1–10, and GMC 305 autopilot. |
| `30-steam-gauges.json` | **Steam Gauges (+ GNS 530)** | C172 Classic, C152, PA-28, Comanche, DR400, Duke, analog GA | Inherits universal AP/radios/HDG/ALT/BARO/switch-panel softkeys, and maps the right-hand FMS/nav keys and RANGE to GNS 530 (`AS530_*`). |

## Writing or editing profiles

Each profile is a plain JSON file in `profiles/`. Saving any file hot-reloads immediately.

```json
{
  "id": "my-plane",
  "name": "My Aircraft",
  "extends": "universal",
  "priority": 40,
  "match": ["MyAircraftName"],
  "exclude": ["G1000"],
  "bindings": {
    "SOFTKEY_1": "K:TOGGLE_GPS_DRIVES_NAV1",
    "RANGE_DEC": "H:AS3X_Touch_1_Knob_Inner_R_DEC",
    "HDG_PUSH": "INTERNAL:SYNC_HDG"
  },
  "longPress": {
    "CLR": "H:AS1000_{G1000_UNIT}_CLR_Long"
  }
}
```

### Action syntax

- **`K:<EVENT_NAME>`** or **`K:<EVENT_NAME>:<DATA>`** — Standard SimConnect event (e.g. `K:AP_MASTER`, `K:AP_ALT_VAR_INC:1000`, `K:TOGGLE_FLIGHT_DIRECTOR:1`).
- **`H:<GAUGE_EVENT>`** — HTML gauge event sent via the embedded `MagentaBridgeModule.wasm` over CommBus channel `magenta.bridge` (e.g. `H:AS1000_PFD_SOFTKEYS_1`, `H:AS3X_Touch_1_Knob_Inner_R_INC`).
- **`INTERNAL:<COMMAND>`** — Built-in bridge actions:
  - `INTERNAL:TOGGLE_COM_BANK` — toggles COM1 ↔ COM2 tuning
  - `INTERNAL:TOGGLE_NAV_BANK` — toggles NAV1 ↔ NAV2 tuning
  - `INTERNAL:TOGGLE_G1000_UNIT` — toggles G1000 target PFD ↔ MFD
  - `INTERNAL:SYNC_HDG` — syncs heading bug to live magnetic heading (`HEADING_BUG_SET`)
  - `INTERNAL:SYNC_ALT` — syncs AP altitude bug to live altitude (nearest 100 ft)
- **Sequences (`;`)** — Run multiple events in order (e.g. `H:EventA;H:EventB`).
- **Placeholders:** `{COM_PREFIX}` (`COM` / `COM2`), `{COM_NUM}` (`1` / `2`), `{NAV_PREFIX}` (`NAV1` / `NAV2`), `{NAV_NUM}` (`1` / `2`), `{G1000_UNIT}` (`PFD` / `MFD`).

### MGX1000 control names (73 inputs)

| Group | Control Names |
| --- | --- |
| **Autopilot** | `AP`, `FD`, `HDG`, `ALT`, `NAV`, `VNV`, `APR`, `BC`, `VS`, `NOSE_UP`, `FLC`, `NOSE_DN` |
| **FMS / Nav Keys** | `DIRECT_TO`, `MENU`, `FPL`, `PROC`, `CLR`, `ENT` |
| **Softkeys** | `SOFTKEY_1` through `SOFTKEY_12` |
| **Swap & Volume** | `NAV_SWAP`, `COM_SWAP`, `NAV_VOL_DEC`, `NAV_VOL_INC`, `NAV_VOL_PUSH`, `COM_VOL_DEC`, `COM_VOL_INC`, `COM_VOL_PUSH` |
| **HDG Knob** | `HDG_DEC`, `HDG_INC`, `HDG_PUSH` |
| **NAV Knob** | `NAV_MHZ_DEC`, `NAV_MHZ_INC`, `NAV_KHZ_DEC`, `NAV_KHZ_INC`, `NAV_PUSH` |
| **ALT Knob** | `ALT_1000_DEC`, `ALT_1000_INC`, `ALT_100_DEC`, `ALT_100_INC`, `ALT_PUSH` |
| **COM Knob** | `COM_MHZ_DEC`, `COM_MHZ_INC`, `COM_KHZ_DEC`, `COM_KHZ_INC`, `COM_PUSH` |
| **BARO / CRS Knob** | `BARO_DEC`, `BARO_INC`, `CRS_DEC`, `CRS_INC`, `CRS_PUSH` |
| **FMS Knob** | `FMS_OUTER_DEC`, `FMS_OUTER_INC`, `FMS_INNER_DEC`, `FMS_INNER_INC`, `FMS_PUSH` |
| **7-Way RANGE / PAN** | `RANGE_DEC`, `RANGE_INC`, `PAN_LEFT`, `PAN_RIGHT`, `PAN_UP`, `PAN_DOWN`, `PAN_PUSH` |

## Troubleshooting and diagnostics

- **Open Log File** from the tray menu (`%LOCALAPPDATA%\MagentaMGX1000\bridge.log`) to see detected aircraft titles, active profile, and SimConnect status.
- Toggle **Log Button Presses (Debug)** in the tray menu to trace every physical button press and dispatched action in real time.
- If SimConnect is not auto-detected on a non-standard install, copy `SimConnect.dll` (or `SimConnect_internal.dll` from your MSFS folder) next to `MagentaMGX1000.exe`.

## Building from source

Requires the **.NET 8 SDK** on Windows:

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist/MagentaMGX1000
```

## Feedback

If something breaks, or you wish it worked another way, tell me. The [feedback form](https://magentadebrief.com/feedback/?app=mgx1000) comes straight to my inbox. You can also [open an issue](https://github.com/flyingsotong/magenta-mgx1000/issues), ask for a profile for your aircraft, or email [alan@magentadebrief.com](mailto:alan@magentadebrief.com).

## Supporting this

I don’t charge for this app. If it saved you some time at the sim, you can leave a tip at [magentadebrief.com/donate](https://magentadebrief.com/donate/). It’s one-off, there’s no account, and the app works the same whether you do or not.

## About

I’m Alan Soon. I’m a recreational pilot and I run [Magenta Debrief](https://magentadebrief.com/about/), where I write about learning to fly in Asia-Pacific and the sim gear I test. I bought the MGX1000 for my own sim and wrote this app so it would work in the aircraft I fly.

Magenta isn’t a flight school or an aircraft shop, and reviews aren’t sponsored. There are more free tools on the [Magenta tools page](https://magentadebrief.com/tools/) and on [Flightsim.to](https://flightsim.to/profile/magentadebrief).

## License

MIT — see [LICENSE](LICENSE). Not affiliated with or endorsed by MOZA. Magenta MGX1000 is a Magenta Debrief project.

---

<p align="center">
  <a href="https://magentadebrief.com">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="docs/magenta-lockup-dark.png">
      <img src="docs/magenta-lockup-light.png" alt="Magenta Debrief" width="200">
    </picture>
  </a>
</p>

The Magenta Debrief name and logo are trademarks of Magenta Debrief and are not covered by the project’s license.
