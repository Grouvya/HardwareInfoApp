# Microsoft Store Listing Copy — Hardware Info

Copy and paste these fields directly into **Microsoft Partner Center → Store listings → English (United States)**.

---

## App Name (Reserve one in Partner Center)
- Primary suggestion: `Hardware Info — PC Specs`
- Alternatives: `Hardware Info for Windows 11`, `Grouvya Hardware Info`

## Category & Subcategory
- **Category:** Utilities & tools
- **Subcategory:** System utilities

## Short Description (≤ 200 characters)
Fast, lightweight, privacy-first hardware and system information utility for Windows 11. View CPU, GPU & VRAM, RAM, storage, motherboard/BIOS, network, and OS details instantly.

## Full Description
Hardware Info gives you a clean, instant overview of your Windows 11 PC's hardware and operating system—with zero telemetry, zero ads, and built-in Privacy Mode enabled by default.

Designed with a native Windows 11 Fluent dark interface, Hardware Info reads your local system specifications asynchronously so it opens immediately and never slows you down.

**What You Can Inspect:**
- **System Overview:** At-a-glance summary cards for CPU, GPU, RAM, storage, motherboard, and Windows version, plus visual memory and disk utilization bars.
- **Processor (CPU):** Model name, manufacturer, architecture, socket, physical cores, logical threads, clock speeds, L2/L3 cache, virtualization status, and snapshot load.
- **Graphics (GPU & Display):** GPU model, accurate dedicated VRAM (including cards with more than 4 GB VRAM), driver version & date, active resolution, and refresh rate.
- **Memory (RAM):** Total, used, and available memory with per-slot DIMM details (capacity, DDR generation, speed in MHz, form factor, manufacturer, and part number).
- **Storage & Disks:** Physical drives (model, interface, capacity, partitions, status) and mounted logical volumes with free/used space progress bars.
- **Motherboard & BIOS:** Board manufacturer, model, BIOS vendor/version/release date, SMBIOS version, UEFI mode, and Secure Boot status.
- **Network Adapters:** Active and available interfaces, link speed, MAC address, IPv4/IPv6 addresses, default gateways, and DNS servers.
- **OS & Power:** Windows edition, display version, full build number, architecture, uptime, active power plan, and battery status (on laptops).

**Built with Privacy & Security in Mind:**
- **Privacy Mode (On by Default):** Automatically redacts sensitive machine identifiers (serial numbers, MAC/IP addresses, computer name, and username) in both the UI and copied text reports—ideal for sharing specs safely in screenshots or support forums.
- **One-Click Copy Report:** Export a clean plain-text hardware summary straight to your clipboard.
- **100% Local & Offline:** Runs with standard user privileges (no administrator prompt required) and never collects or transmits telemetry.

Created with <3 by Grouvya!

## Product Features (Paste into individual feature fields)
1. Native Windows 11 Fluent dark interface with crisp high-DPI scaling
2. Privacy Mode enabled by default to redact serial numbers, MAC/IP addresses, and usernames
3. Accurate dedicated GPU VRAM detection including >4 GB graphics cards
4. Detailed per-DIMM RAM breakdown (capacity, DDR type, MHz speed, manufacturer, part number)
5. Physical drives and logical volume usage bars
6. Motherboard, BIOS/UEFI, and Secure Boot inspection
7. One-click Copy Report for clean plain-text hardware summaries
8. Zero telemetry, zero ads, and no administrator privileges required

## Search Terms (Max 7, ≤ 30 characters each)
1. `hardware info`
2. `pc specs`
3. `system information`
4. `gpu vram`
5. `cpu specs`
6. `ram info`
7. `windows 11 specs`

## What's New in This Version (1.0.0.0)
Initial release of Hardware Info for Windows 11:
- Full hardware overview across CPU, GPU, RAM, Storage, Motherboard/BIOS, Network, and OS/Power
- Built-in Privacy Mode (enabled by default)
- One-click Refresh and Copy Report

---

## Notes for Certification (Paste into Submission Options → Notes for Certification)
> **Important:** Required for `runFullTrust` Desktop Bridge packages.

```text
This is a read-only local Windows 11 hardware and system information utility.

Justification for runFullTrust capability:
- The application is a native WPF (.NET Framework) desktop app packaged via MSIX Desktop Bridge.
- It performs strictly read-only local WMI (Win32_Processor, Win32_VideoController, Win32_PhysicalMemory, Win32_DiskDrive, Win32_BaseBoard, Win32_BIOS, Win32_OperatingSystem, Win32_Battery) and read-only Registry queries (HKLM display adapter VRAM size, Windows version/UBR, Secure Boot state) to display local hardware specifications.
- No administrator elevation is requested (manifest uses level="asInvoker").
- No login or account is required to test the application.
- No telemetry or user data is collected or transmitted. The only external navigation is an optional user-clicked hyperlink in the sidebar footer that opens in the default web browser.
```

## Age Ratings (IARC Questionnaire)
- Answer **No** to all violence, sexual content, language, gambling, user interaction, location sharing, and digital purchase prompts.
- Expected rating: **ESRB Everyone (E) / PEGI 3 / USK 0**.
