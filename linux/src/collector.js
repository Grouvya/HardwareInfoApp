'use strict';

const fs = require('fs');
const os = require('os');
const path = require('path');
const { execFileSync, execFile } = require('child_process');

const IS_LINUX = process.platform === 'linux';

function readText(filePath, fallback = '') {
  try {
    return fs.readFileSync(filePath, 'utf8').trim();
  } catch {
    return fallback;
  }
}

function safeExec(cmd, args, timeoutMs = 2000) {
  try {
    return execFileSync(cmd, args, {
      encoding: 'utf8',
      timeout: timeoutMs,
      stdio: ['ignore', 'pipe', 'ignore'],
      maxBuffer: 2 * 1024 * 1024
    }).trim();
  } catch {
    return '';
  }
}

function cleanStr(val, fallback = 'N/A') {
  if (val === null || val === undefined) return fallback;
  const cleaned = String(val).replace(/[\x00-\x1F\x7F]/g, '').trim().slice(0, 256);
  return cleaned.length > 0 ? cleaned : fallback;
}

function formatBytes(bytes) {
  const b = Number(bytes) || 0;
  if (b <= 0) return '0 B';
  const units = ['B', 'KB', 'MB', 'GB', 'TB', 'PB'];
  let val = b;
  let idx = 0;
  while (val >= 1024 && idx < units.length - 1) {
    val /= 1024;
    idx++;
  }
  return `${val.toFixed(val >= 100 ? 0 : 2)} ${units[idx]}`;
}

function formatClockMhz(mhz) {
  const m = Number(mhz) || 0;
  if (m <= 0) return 'N/A';
  if (m >= 1000) return `${(m / 1000).toFixed(2)} GHz (${Math.round(m)} MHz)`;
  return `${Math.round(m)} MHz`;
}

function formatUptime(sec) {
  const total = Math.max(0, Math.floor(sec || 0));
  const d = Math.floor(total / 86400);
  const h = Math.floor((total % 86400) / 3600);
  const m = Math.floor((total % 3600) / 60);
  return `${d}d ${h}h ${m}m`;
}

function collectCpu() {
  const cpus = os.cpus() || [];
  const first = cpus[0] || {};
  const info = {
    name: cleanStr(first.model, 'Unknown Processor'),
    manufacturer: 'N/A',
    architecture: os.arch(),
    physicalCores: Math.max(1, Math.floor(cpus.length / 2)),
    logicalProcessors: cpus.length || 1,
    maxClockMhz: first.speed || 0,
    currentClockMhz: first.speed || 0,
    cacheSize: 'N/A',
    virtualization: 'N/A'
  };

  if (IS_LINUX) {
    const raw = readText('/proc/cpuinfo');
    if (raw) {
      const mModel = raw.match(/^model name\s*:\s*(.+)$/m);
      const mVendor = raw.match(/^vendor_id\s*:\s*(.+)$/m);
      const mCores = raw.match(/^cpu cores\s*:\s*(\d+)$/m);
      const mCache = raw.match(/^cache size\s*:\s*(.+)$/m);
      const mFlags = raw.match(/^flags\s*:\s*(.+)$/m);
      if (mModel) info.name = cleanStr(mModel[1], info.name);
      if (mVendor) info.manufacturer = cleanStr(mVendor[1]);
      if (mCores) info.physicalCores = parseInt(mCores[1], 10) || info.physicalCores;
      if (mCache) info.cacheSize = cleanStr(mCache[1]);
      if (mFlags) {
        info.virtualization = /\b(vmx|svm)\b/.test(mFlags[1]) ? 'Enabled (VT-x / AMD-V)' : 'Not Detected';
      }
    }
    const maxKhz = parseInt(readText('/sys/devices/system/cpu/cpu0/cpufreq/cpuinfo_max_freq'), 10);
    if (maxKhz > 0) info.maxClockMhz = Math.round(maxKhz / 1000);
    const curKhz = parseInt(readText('/sys/devices/system/cpu/cpu0/cpufreq/scaling_cur_freq'), 10);
    if (curKhz > 0) info.currentClockMhz = Math.round(curKhz / 1000);
  }
  return info;
}

function collectGpus() {
  const gpus = [];
  if (!IS_LINUX) {
    gpus.push({ name: 'Host GPU (Linux /sys/class/drm & lspci on Linux)', vramBytes: 0, driverVersion: 'N/A', status: 'OK' });
    return gpus;
  }

  // Try nvidia-smi first for exact NVIDIA VRAM & driver
  const nvOut = safeExec('nvidia-smi', ['--query-gpu=name,memory.total,driver_version', '--format=csv,noheader,nounits']);
  if (nvOut) {
    for (const line of nvOut.split('\n')) {
      const parts = line.split(',').map(s => s.trim());
      if (parts.length >= 3) {
        gpus.push({
          name: cleanStr(parts[0], 'NVIDIA GPU'),
          vramBytes: (parseFloat(parts[1]) || 0) * 1024 * 1024,
          driverVersion: cleanStr(parts[2]),
          status: 'Active'
        });
      }
    }
  }

  // Fallback / additional GPUs via lspci
  if (gpus.length === 0) {
    const pci = safeExec('lspci', ['-mm']);
    for (const line of pci.split('\n')) {
      if (/(VGA compatible controller|3D controller|Display controller)/i.test(line)) {
        const quoted = line.match(/"([^"]*)"/g) || [];
        const vendor = quoted[1] ? quoted[1].replace(/"/g, '') : '';
        const device = quoted[2] ? quoted[2].replace(/"/g, '') : line;
        let vram = 0;
        try {
          const cards = fs.readdirSync('/sys/class/drm').filter(d => /^card\d+$/.test(d));
          for (const c of cards) {
            const v = parseInt(readText(`/sys/class/drm/${c}/device/mem_info_vram_total`), 10);
            if (v > vram) vram = v;
          }
        } catch {}
        gpus.push({
          name: cleanStr(`${vendor} ${device}`.trim(), 'Linux GPU'),
          vramBytes: vram,
          driverVersion: 'Kernel DRM / Mesa',
          status: 'Active'
        });
      }
    }
  }
  return gpus;
}

function collectMemory() {
  let total = os.totalmem();
  let avail = os.freemem();
  if (IS_LINUX) {
    const raw = readText('/proc/meminfo');
    const mTot = raw.match(/^MemTotal:\s+(\d+)\s+kB/m);
    const mAvail = raw.match(/^MemAvailable:\s+(\d+)\s+kB/m);
    if (mTot) total = parseInt(mTot[1], 10) * 1024;
    if (mAvail) avail = parseInt(mAvail[1], 10) * 1024;
  }
  const used = Math.max(0, total - avail);
  const usagePercent = total > 0 ? Math.round((used / total) * 100) : 0;
  return { totalBytes: total, availableBytes: avail, usedBytes: used, usagePercent };
}

function collectStorage() {
  const physicalDisks = [];
  const volumes = [];

  if (IS_LINUX) {
    const lsblkRaw = safeExec('lsblk', ['-b', '-J', '-o', 'NAME,TYPE,MODEL,SIZE,TRAN,ROTA,SERIAL']);
    if (lsblkRaw) {
      try {
        const parsed = JSON.parse(lsblkRaw);
        for (const dev of (parsed.blockdevices || [])) {
          if (dev.type !== 'disk') continue;
          const tran = (dev.tran || '').toUpperCase();
          const rota = dev.rota === true || dev.rota === '1' || dev.rota === 1;
          let kind = rota ? 'HDD' : 'SSD';
          if (tran === 'NVME') kind = 'NVMe SSD';
          else if (tran === 'USB') kind = rota ? 'USB HDD' : 'USB SSD';
          physicalDisks.push({
            model: cleanStr(dev.model || dev.name, 'Linux Disk'),
            driveKind: kind,
            busType: tran || 'Standard',
            sizeBytes: Number(dev.size) || 0,
            serialNumber: cleanStr(dev.serial, 'N/A'),
            healthStatus: 'Healthy'
          });
        }
      } catch {}
    }

    const dfRaw = safeExec('df', ['-B1', '-T', '--output=source,fstype,size,used,avail,target']);
    if (dfRaw) {
      const lines = dfRaw.split('\n').slice(1);
      for (const line of lines) {
        const parts = line.trim().split(/\s+/);
        if (parts.length < 6) continue;
        const src = parts[0];
        const fstype = parts[1];
        if (!src.startsWith('/dev/') || fstype === 'squashfs' || fstype === 'tmpfs') continue;
        const total = Number(parts[2]) || 0;
        const used = Number(parts[3]) || 0;
        const free = Number(parts[4]) || 0;
        const mount = parts.slice(5).join(' ');
        volumes.push({
          mountPoint: mount,
          device: src,
          fileSystem: fstype,
          totalBytes: total,
          usedBytes: used,
          freeBytes: free,
          usagePercent: total > 0 ? Math.round((used / total) * 100) : 0
        });
      }
    }
  }
  return { physicalDisks, volumes };
}

function collectMotherboard() {
  const dmi = '/sys/class/dmi/id';
  const isUefi = IS_LINUX && fs.existsSync('/sys/firmware/efi');
  let secureBoot = 'Not Available';
  if (isUefi) {
    try {
      const efivars = fs.readdirSync('/sys/firmware/efi/efivars');
      const sbFile = efivars.find(f => f.startsWith('SecureBoot-'));
      if (sbFile) {
        const buf = fs.readFileSync(path.join('/sys/firmware/efi/efivars', sbFile));
        if (buf.length > 0) secureBoot = buf[buf.length - 1] === 1 ? 'Enabled' : 'Disabled';
      }
    } catch {
      secureBoot = 'UEFI (Check mokutil)';
    }
  }
  return {
    boardManufacturer: cleanStr(readText(`${dmi}/board_vendor`), 'N/A'),
    boardProduct: cleanStr(readText(`${dmi}/board_name`), 'N/A'),
    boardVersion: cleanStr(readText(`${dmi}/board_version`), 'N/A'),
    boardSerial: cleanStr(readText(`${dmi}/board_serial`), 'N/A'),
    systemManufacturer: cleanStr(readText(`${dmi}/sys_vendor`), 'N/A'),
    systemModel: cleanStr(readText(`${dmi}/product_name`), 'N/A'),
    biosManufacturer: cleanStr(readText(`${dmi}/bios_vendor`), 'N/A'),
    biosVersion: cleanStr(readText(`${dmi}/bios_version`), 'N/A'),
    biosReleaseDate: cleanStr(readText(`${dmi}/bios_date`), 'N/A'),
    firmwareType: isUefi ? 'UEFI' : (IS_LINUX ? 'Legacy BIOS' : 'N/A'),
    secureBoot
  };
}

function collectNetwork() {
  const ifaces = os.networkInterfaces();
  const list = [];
  for (const [name, addrs] of Object.entries(ifaces)) {
    if (!addrs || name === 'lo') continue;
    const ipv4 = [];
    const ipv6 = [];
    let mac = 'N/A';
    for (const a of addrs) {
      if (a.internal) continue;
      if (a.mac && a.mac !== '00:00:00:00:00:00') mac = a.mac.toUpperCase();
      if (a.family === 'IPv4' || a.family === 4) ipv4.push(a.address);
      else if ((a.family === 'IPv6' || a.family === 6) && !a.address.startsWith('fe80')) ipv6.push(a.address);
    }
    if (ipv4.length === 0 && ipv6.length === 0 && mac === 'N/A') continue;
    list.push({
      name,
      status: ipv4.length > 0 ? 'Up' : 'Connected',
      macAddress: mac,
      ipv4: ipv4.join(', ') || 'None',
      ipv6: ipv6.join(', ') || 'None'
    });
  }
  return list;
}

function collectPeripherals() {
  const displays = [];
  const audioDevices = [];
  const usbDevices = [];

  if (IS_LINUX) {
    const xr = safeExec('xrandr', ['--current']);
    if (xr) {
      for (const line of xr.split('\n')) {
        const m = line.match(/^(\S+)\s+connected\s+(primary\s+)?(\d+x\d+)/);
        if (m) {
          displays.push({
            name: m[1],
            resolution: m[3],
            isPrimary: Boolean(m[2])
          });
        }
      }
    }

    const pactl = safeExec('pactl', ['list', 'short', 'sinks']);
    if (pactl) {
      for (const line of pactl.split('\n')) {
        const parts = line.split('\t');
        if (parts.length >= 2) {
          audioDevices.push({ name: cleanStr(parts[1]), status: cleanStr(parts[parts.length - 1], 'OK') });
        }
      }
    }

    const lsusb = safeExec('lsusb', []);
    if (lsusb) {
      for (const line of lsusb.split('\n')) {
        const m = line.match(/ID\s+[0-9a-f]{4}:[0-9a-f]{4}\s+(.+)$/i);
        if (m && !/root hub/i.test(m[1])) {
          usbDevices.push({ name: cleanStr(m[1]), category: 'USB' });
          if (usbDevices.length >= 20) break;
        }
      }
    }
  }
  return { displays, audioDevices, usbDevices };
}

function collectProcessesAndAutostart() {
  const topProcesses = [];
  const startupApps = [];

  if (IS_LINUX) {
    const psRaw = safeExec('ps', ['-eo', 'pid,comm,rss', '--sort=-rss']);
    if (psRaw) {
      for (const line of psRaw.split('\n').slice(1, 13)) {
        const parts = line.trim().split(/\s+/);
        if (parts.length >= 3) {
          topProcesses.push({
            pid: parseInt(parts[0], 10) || 0,
            name: cleanStr(parts[1]),
            memoryMb: (parseInt(parts[2], 10) || 0) / 1024.0
          });
        }
      }
    }

    const dirs = [
      { dir: path.join(os.homedir(), '.config', 'autostart'), scope: 'User' },
      { dir: '/etc/xdg/autostart', scope: 'System' }
    ];
    for (const d of dirs) {
      try {
        for (const f of fs.readdirSync(d.dir)) {
          if (!f.endsWith('.desktop')) continue;
          const raw = readText(path.join(d.dir, f));
          const mName = raw.match(/^Name=(.+)$/m);
          const mExec = raw.match(/^Exec=(.+)$/m);
          startupApps.push({
            name: cleanStr(mName ? mName[1] : f.replace('.desktop', '')),
            scope: d.scope,
            command: cleanStr(mExec ? mExec[1] : f)
          });
          if (startupApps.length >= 20) break;
        }
      } catch {}
    }
  }
  return { topProcesses, startupApps };
}

function collectOsAndBattery() {
  let caption = `${os.type()} ${os.release()}`;
  let version = os.release();
  if (IS_LINUX) {
    const osRel = readText('/etc/os-release');
    const mPretty = osRel.match(/^PRETTY_NAME="?([^"\n]+)"?/m);
    const mVer = osRel.match(/^VERSION_ID="?([^"\n]+)"?/m);
    if (mPretty) caption = cleanStr(mPretty[1], caption);
    if (mVer) version = cleanStr(mVer[1], version);
  }

  let userName = 'user';
  try { userName = os.userInfo().username; } catch {}

  const osInfo = {
    caption,
    displayVersion: version,
    kernel: os.release(),
    architecture: os.arch(),
    desktop: cleanStr(process.env.XDG_CURRENT_DESKTOP || process.env.DESKTOP_SESSION, 'N/A'),
    sessionType: cleanStr(process.env.XDG_SESSION_TYPE, IS_LINUX ? 'TTY / Unknown' : process.platform),
    computerName: os.hostname(),
    userName,
    uptime: formatUptime(os.uptime())
  };

  const battery = { hasBattery: false, name: 'Desktop / AC Power', chargePercent: 100, status: 'AC Power' };
  if (IS_LINUX) {
    try {
      const ps = fs.readdirSync('/sys/class/power_supply').find(d => d.startsWith('BAT'));
      if (ps) {
        const cap = parseInt(readText(`/sys/class/power_supply/${ps}/capacity`), 10);
        const st = readText(`/sys/class/power_supply/${ps}/status`, 'Unknown');
        battery.hasBattery = true;
        battery.name = ps;
        battery.chargePercent = isNaN(cap) ? 0 : cap;
        battery.status = cleanStr(st);
      }
    } catch {}
  }

  return { os: osInfo, battery };
}

function collectHealth(mb, osInfo) {
  const hasTpm = IS_LINUX && (fs.existsSync('/dev/tpmrm0') || fs.existsSync('/dev/tpm0'));
  const hasVulkan = IS_LINUX && Boolean(safeExec('which', ['vulkaninfo']));
  const hasGamemode = IS_LINUX && Boolean(safeExec('which', ['gamemoderun']));
  return {
    tpmStatus: hasTpm ? 'TPM 2.0 Present (/dev/tpmrm0)' : 'Not Detected',
    secureBootStatus: mb.secureBoot,
    firmwareMode: mb.firmwareType,
    sessionType: osInfo.sessionType,
    vulkanStatus: hasVulkan ? 'Vulkan Tools Detected' : 'Check Mesa / NVIDIA Vulkan',
    gameModeStatus: hasGamemode ? 'Feral GameMode Installed' : 'Not Installed'
  };
}

function collectAll() {
  const cpu = collectCpu();
  const gpus = collectGpus();
  const memory = collectMemory();
  const { physicalDisks, volumes } = collectStorage();
  const motherboard = collectMotherboard();
  const networkAdapters = collectNetwork();
  const { displays, audioDevices, usbDevices } = collectPeripherals();
  const { topProcesses, startupApps } = collectProcessesAndAutostart();
  const { os: osInfo, battery } = collectOsAndBattery();
  const health = collectHealth(motherboard, osInfo);

  return {
    collectedAt: new Date().toISOString(),
    cpu,
    gpus,
    memory,
    physicalDisks,
    volumes,
    motherboard,
    networkAdapters,
    displays,
    audioDevices,
    usbDevices,
    topProcesses,
    startupApps,
    health,
    os: osInfo,
    battery
  };
}

function runPingTests() {
  const targets = [
    { label: 'Cloudflare DNS', host: '1.1.1.1' },
    { label: 'Google DNS', host: '8.8.8.8' },
    { label: 'Quad9 DNS', host: '9.9.9.9' }
  ];

  return Promise.all(targets.map(t => new Promise(resolve => {
    const args = process.platform === 'win32' ? ['-n', '1', '-w', '1500', t.host] : ['-c', '1', '-W', '2', t.host];
    execFile('ping', args, { timeout: 2500 }, (err, stdout) => {
      if (err || !stdout) {
        resolve({ label: t.label, host: t.host, success: false, roundtripMs: -1 });
        return;
      }
      const m = stdout.match(/time[=<]\s*([\d.]+)\s*ms/i);
      resolve({
        label: t.label,
        host: t.host,
        success: Boolean(m),
        roundtripMs: m ? Math.round(parseFloat(m[1])) : 0
      });
    });
  })));
}

module.exports = {
  collectAll,
  runPingTests,
  formatBytes,
  formatClockMhz
};
