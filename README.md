# Hardware Info

A desktop utility for viewing PC hardware and system information. The Windows edition uses WPF and .NET Framework and collects data through Windows APIs, WMI and the registry. A separate, smaller Linux edition is also included.

## Features

- Inspect the CPU, GPU, memory, disks, motherboard, firmware, network adapters, displays, audio devices and Windows version.
- View live utilization, processes, startup apps, health and gaming settings, and run a quick benchmark.
- Search the collected information, use the mini HUD, and copy or export reports as TXT, HTML, JSON or a PNG spec card.
- Switch between English and Georgian and customize the window appearance.
- Use Privacy Mode to mask selected identifiers; it is enabled by default on a fresh installation. Review reports and screenshots before sharing them, since other displayed information may still identify your system.

## Requirements

- 64-bit Windows 11 with .NET Framework 4.x.
- Windows PowerShell to build from source. `build.ps1` uses the .NET Framework compiler installed under `C:\Windows\Microsoft.NET\Framework64\v4.0.30319`.
- The Windows SDK packaging tools are additionally needed to build MSIX packages.

Hardware and sensor details depend on device drivers and Windows permissions; unavailable values may be shown as unknown or omitted.

## Build and run

From the project directory in PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\HardwareInfo.exe
```

The build script replaces `HardwareInfo.exe` in the project directory. To build an MSIX package, see `build-msix.ps1` or `build-store-msix.ps1` and the existing [Store submission guide](store/SUBMISSION_GUIDE.md). Store packages require the appropriate Partner Center identity.

## Using the app

Use the sidebar to select a category. Refresh with **F5**, search with **Ctrl+F**, export with **Ctrl+E**, open the mini HUD with **Ctrl+M**, toggle privacy with **Ctrl+P**, and switch language with **Ctrl+L**. The system tray also provides shortcuts.

Settings are stored locally at `%LocalAppData%\Grouvya\HardwareInfo\settings.ini`. Privacy Mode is a persisted preference, so it remains off if you turn it off. Reports and PNG cards are saved only when you choose an export destination. The optional ping test sends ICMP requests to public DNS servers; the support link opens an external website. See the [privacy policy](store/PRIVACY_POLICY.md) for details.

## Linux edition

The Linux edition displays a basic system, CPU, memory, root filesystem, graphics and network overview. It can copy or export TXT and JSON reports. It does **not** yet have feature parity with the Windows edition: live telemetry, detailed hardware information, benchmarks, localization, and the mini HUD are not included. GPU identifiers are shown as numeric vendor and device IDs when available.

Run it on a Linux desktop with Python 3 and Tkinter installed:

```sh
python3 linux/hardware_info.py
```

Tests use the standard library: `python3 -m unittest discover -s linux`.

The experimental Snapcraft recipe is in `snap/snapcraft.yaml`. With Snapcraft installed on a supported Linux build host, build with `snapcraft pack`; a local development-grade snap can be installed with `sudo snap install --dangerous <snap-file>`. The `hardware-observe` and `system-observe` interfaces may need manual connection; confinement and permissions can limit which hardware details are available. The Windows application cannot itself run as a Linux snap.
