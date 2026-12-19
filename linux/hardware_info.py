#!/usr/bin/env python3
"""A small Linux-native hardware overview for Hardware Info."""

import json
import os
import platform
import shutil
from pathlib import Path


def _read(path):
    try:
        return Path(path).read_text(encoding="utf-8", errors="replace").strip()
    except OSError:
        return ""


def _key_values(text, separator=":"):
    result = {}
    for line in text.splitlines():
        key, found, value = line.partition(separator)
        if found:
            result[key.strip()] = value.strip().strip('"')
    return result


def _memory(text):
    values = _key_values(text)
    result = {}
    for key in ("MemTotal", "MemAvailable"):
        parts = values.get(key, "").split()
        if parts and parts[0].isdigit():
            result[key] = int(parts[0]) * 1024
    return result


def _size(value):
    if value is None:
        return "Unavailable"
    amount = float(value)
    for unit in ("B", "KiB", "MiB", "GiB", "TiB"):
        if amount < 1024 or unit == "TiB":
            return f"{amount:.1f} {unit}"
        amount /= 1024


def collect(proc="/proc", sys="/sys", etc="/etc", disk_path="/"):
    """Collect a modest, unprivileged snapshot without machine identifiers."""
    proc, sys, etc = Path(proc), Path(sys), Path(etc)
    cpu = _key_values(_read(proc / "cpuinfo").split("\n\n", 1)[0])
    memory = _memory(_read(proc / "meminfo"))
    os_info = _key_values(_read(etc / "os-release"), "=")
    total = memory.get("MemTotal")
    available = memory.get("MemAvailable")
    try:
        disk = shutil.disk_usage(disk_path)
        disk_total, disk_free = disk.total, disk.free
    except OSError:
        disk_total = disk_free = None

    graphics = []
    drm = sys / "class" / "drm"
    for card in sorted(drm.glob("card[0-9]*")):
        if not card.name[4:].isdigit():
            continue
        device = card / "device"
        vendor, model = _read(device / "vendor"), _read(device / "device")
        if vendor or model:
            graphics.append(f"{card.name}: vendor {vendor or 'unknown'}, device {model or 'unknown'}")

    interfaces = []
    for interface in sorted((sys / "class" / "net").glob("*")):
        if interface.name == "lo":
            continue
        state = _read(interface / "operstate") or "unknown"
        interfaces.append(f"{interface.name}: {state}")

    return {
        "System": {
            "Operating system": os_info.get("PRETTY_NAME", "Linux"),
            "Kernel": platform.release(),
            "Architecture": platform.machine(),
        },
        "Processor": {
            "Model": cpu.get("model name") or cpu.get("Hardware") or cpu.get("Processor") or "Unavailable",
            "Logical processors": str(os.cpu_count() or "Unavailable"),
        },
        "Memory": {
            "Total": _size(total),
            "Available": _size(available),
            "Used": _size(max(0, total - available)) if total is not None and available is not None else "Unavailable",
        },
        "Storage": {
            "Root filesystem total": _size(disk_total),
            "Root filesystem free": _size(disk_free),
        },
        "Graphics": {"Devices": "\n".join(graphics) or "Unavailable"},
        "Network": {"Interfaces": "\n".join(interfaces) or "Unavailable"},
    }


def format_text(snapshot):
    return "\n\n".join(
        "[" + section + "]\n" + "\n".join(f"{key}: {value}" for key, value in items.items())
        for section, items in snapshot.items()
    ) + "\n"


def main():
    import tkinter as tk
    from tkinter import filedialog, messagebox, ttk

    root = tk.Tk()
    root.title("Hardware Info - Linux")
    root.geometry("800x600")
    frame = ttk.Frame(root, padding=12)
    frame.pack(fill="both", expand=True)
    toolbar = ttk.Frame(frame)
    toolbar.pack(fill="x")
    text = tk.Text(frame, wrap="word", state="disabled", font=("TkFixedFont", 10))
    scrollbar = ttk.Scrollbar(frame, orient="vertical", command=text.yview)
    text.configure(yscrollcommand=scrollbar.set)
    scrollbar.pack(side="right", fill="y")
    text.pack(fill="both", expand=True, pady=(10, 0))
    snapshot = {}

    def refresh():
        nonlocal snapshot
        try:
            snapshot = collect()
            text.configure(state="normal")
            text.delete("1.0", "end")
            text.insert("1.0", format_text(snapshot))
            text.configure(state="disabled")
        except OSError as exc:
            messagebox.showerror("Hardware Info", f"Could not collect hardware information:\n{exc}", parent=root)

    def copy():
        root.clipboard_clear()
        root.clipboard_append(format_text(snapshot))

    def export():
        path = filedialog.asksaveasfilename(
            parent=root, defaultextension=".txt",
            filetypes=[("Text report", "*.txt"), ("JSON report", "*.json")],
        )
        if not path:
            return
        try:
            content = json.dumps(snapshot, ensure_ascii=False, indent=2) + "\n" if path.lower().endswith(".json") else format_text(snapshot)
            Path(path).write_text(content, encoding="utf-8")
        except OSError as exc:
            messagebox.showerror("Hardware Info", f"Could not save report:\n{exc}", parent=root)

    ttk.Button(toolbar, text="Refresh", command=refresh).pack(side="left", padx=(0, 6))
    ttk.Button(toolbar, text="Copy report", command=copy).pack(side="left", padx=(0, 6))
    ttk.Button(toolbar, text="Export", command=export).pack(side="left")
    refresh()
    root.mainloop()


if __name__ == "__main__":
    main()
