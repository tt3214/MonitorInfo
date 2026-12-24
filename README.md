# Monitor Information

Shows every connected display in plain English: name, maker, size, resolution, refresh rate and scaling, ready to copy or save.
Part of Windows Utility Hub. One small `.exe`, no installer, no administrator rights.

## What it shows (per display)
- **From the monitor's EDID:** model name, manufacturer (3-letter PNP ID and friendly name), product code, serial number,
  manufacture week and year, EDID version, physical size in cm and diagonal in inches, native resolution.
- **From Windows:** current resolution and refresh rate, scaling %, orientation, primary yes/no, position on the desktop,
  and connection type (HDMI, DisplayPort, DVI, VGA, internal and more).
- The laptop's own panel is marked **Built-in** (when the graphics driver reports an internal connection).

Anything that cannot be read shows "Not available".

## Serial numbers
**Hide serial numbers** is ticked by default and replaces them with "Hidden" on screen, in Copy all and in saved reports.
Untick it to include them. Nothing is ever sent anywhere.

## How it works
- `Core/Edid.cs` is a pure EDID decoder (header and checksum check, manufacturer ID, descriptors, detailed timing).
- `Sys/Gatherer.cs`: `EnumDisplayMonitors`, `EnumDisplaySettings`, `GetDpiForMonitor`, the EDID bytes in the registry
  (`Enum\DISPLAY\...\Device Parameters`) and WMI `WmiMonitorConnectionParams` for the connection type. All read-only.

## Build and test
```powershell
cd source; dotnet build -c Release          # bin\Release\net48\MonitorInfo.exe
cd ..\tests; dotnet run -c Release          # unit tests (hand-built EDID bytes)
dotnet run -c Release -- --live             # also reads this PC (prints counts only, no serials or models)
```

## Screenshots
`WUH_SAMPLE=1` shows made-up displays ("Example 27Q", "Built-in display"). `WUH_SAMPLE=shown` also unticks the hide box and
`WUH_SAMPLE=bottom` scrolls to the end. Website screenshots use only this sample data.

## Download and verify
- Download `MonitorInfo.exe` and `SHA256.txt` from the [latest release](https://github.com/tt3214/MonitorInfo/releases/latest).
- Check the file before running it: `(Get-FileHash .\MonitorInfo.exe -Algorithm SHA256).Hash` must equal the value in `SHA256.txt`.
- Or build it yourself from this source with the .NET SDK: `dotnet build source -c Release`, and run the tests with `dotnet run -c Release --project tests`.
- The exe is not code-signed yet, so Windows SmartScreen may warn on first run.

## Repository layout
- `source/`: the app. `tests/`: dependency-free test runner. `docs/`: testing notes. `assets/`: icon and screenshots.
- `shared/`: the window, theme and button code that every NeatExe tool compiles into its exe (an identical copy is in each tool's repository).

## More free Windows tools
Part of **[NeatExe](https://neatexe.com)**, a collection of free, portable Windows tools. See the [full list of tools](https://github.com/tt3214/windows-utility-hub), each open source with checksummed releases.

Tool page with download and checksum: https://neatexe.com/tools/monitor-info

## Licence
[MIT](LICENSE).
