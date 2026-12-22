# Monitor Information: testing record

Only results that were actually observed are recorded here.

## Environment
| | |
|---|---|
| OS | Windows 11 Home 26H2 (build 26300) |
| Hardware | One connected display |
| Date | 2026-12-21 |

## Automated tests
`cd tests; dotnet run -c Release -- --live`: 22 passed, 0 failed (20 unit tests, 2 live tests).
- EDID decoder on hand-built 128-byte blocks: valid checksum, bad checksum, bad header, short or null input, manufacturer
  letters (A, Z, GSM), little-endian product code and serial, model and serial descriptors, a 13-character name,
  week/year and model year, physical size and diagonal, native resolution (1920, 2560, 3840 wide), no timing descriptor.
- Connection type names, built-in detection, orientation, mode and position text.
- Report: external display, built-in panel, missing EDID (every value "Not available"), unknown maker, several displays, text layout,
  sample data.
- Hiding: serial text and numeric serial do not appear in a hidden report, and only that row changes.
- Live: 1 display read in under 0.2 s, EDID found and checksum valid, connection type found, 1 primary, mode and scaling
  found, no failed groups. The hidden report contained none of this PC's serial values. The test prints counts only.

## Manual checks
- [x] The release exe started on this PC, window responded, and closed normally (2026-12-21).
- [x] Sample data (`WUH_SAMPLE`) renders in light and dark mode, with serials shown, and scrolled to the end.
- [x] The release exe (`releases/monitor-info/v1.0.0/MonitorInfo.exe`) was used for the screenshots. No real monitor details appear in them.

## Not tested
- [ ] Pressing Copy all, Save report and Refresh in the running window (the report text they use is unit tested).
- [ ] More than one real monitor, a monitor that is unplugged while the app is open, a docking station or a USB display.
- [ ] A real laptop panel being reported as Built-in (this PC reports a DisplayPort connection, so the internal mapping is only unit tested).
- [ ] Rotated (portrait) screens, monitors with negative positions, and mixed scaling such as 100 % and 150 %.
- [ ] VGA, DVI or HDMI connections, and monitors whose EDID has no name or a bad checksum, on real hardware.
- [ ] Windows 10, remote desktop sessions, virtual machines, and PCs where WMI is restricted by policy.
- [ ] High DPI (150 % and above) for the app window itself.
