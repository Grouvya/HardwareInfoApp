# Hardware Info

Hardware Info is a desktop utility for viewing hardware and system information. This repository contains the Windows WPF application and the Linux Electron application supplied in Hardware Info 2.2.0.

## Linux

The Linux edition provides a hardware overview, live telemetry, a quick benchmark, search, English and Georgian interface text, privacy controls, and TXT, HTML, JSON and PNG export. Hardware visibility depends on the system, permissions and installed drivers; some information may be unavailable. Within the snap, the operating-system name may identify the snap's Ubuntu Core base rather than the host distribution.

The Linux application files in `linux/` were extracted from the supplied 2.2.0 AppImage. The Snapcraft recipe packages that **prebuilt AppImage**, not a build produced from these source files. The packaged AppImage's desktop entry uses Electron's `--no-sandbox` option; the snap itself uses strict confinement.

### Install the snap

```sh
sudo snap install hardware-info-grouvya --edge
```

The edge channel is a development release. Some hardware information requires interfaces that are not automatically connected. On systems where access is appropriate, inspect `snap connections hardware-info-grouvya` and connect the needed interfaces explicitly, for example:

```sh
sudo snap connect hardware-info-grouvya:hardware-observe
sudo snap connect hardware-info-grouvya:system-observe
```

The normally auto-connected `network` interface is needed for system information collection; disconnecting it can leave the overview empty.

### Build the snap

Install Snapcraft and a supported build backend, then run `snapcraft pack` from the repository root. The recipe downloads the [2.2.0 AppImage](https://github.com/Grouvya/HardwareInfoApp/releases/tag/v2.2.0), verifies its SHA-256 digest and extracts its embedded filesystem; no FUSE mount is required. Install a locally built development snap with `sudo snap install --dangerous <snap-file>`.

The Linux source manifest declares MIT licensing; the bundled Electron runtime has its own included license notices. The source manifest does not specify a build-time Electron version, so the snap recipe deliberately uses the supplied binary instead of claiming a reproducible source build.

## Windows

The Windows edition uses WPF and .NET Framework with Windows APIs, WMI and the registry. It requires 64-bit Windows 11 and .NET Framework 4.x.

Build from Windows PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\HardwareInfo.exe
```

The script replaces `HardwareInfo.exe` in the project directory. Building MSIX packages additionally requires Windows SDK packaging tools; see `build-msix.ps1`, `build-store-msix.ps1` and the [Store submission guide](store/SUBMISSION_GUIDE.md).

## Privacy

Privacy Mode masks selected identifiers and is enabled by default on a fresh installation. Its state is saved as a preference, so it remains off if you disable it. Review reports and screenshots before sharing them; other system information may still be identifying. The optional ping test contacts public DNS servers, and the support link opens an external website. The existing [privacy policy](store/PRIVACY_POLICY.md) describes the Windows edition.
