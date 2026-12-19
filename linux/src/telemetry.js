'use strict';

const fs = require('fs');
const os = require('os');
const { execFileSync } = require('child_process');

const IS_LINUX = process.platform === 'linux';

class LiveTelemetrySampler {
  constructor() {
    this._prevCpu = null;
    this._prevNet = null;
    this._prevTime = Date.now();
  }

  sample() {
    const cpuPercent = this._sampleCpu();
    const { ramPercent, ramUsedBytes, ramTotalBytes } = this._sampleRam();
    const { netDownBytesPerSec, netUpBytesPerSec } = this._sampleNet();
    const { gpuPercent, gpuVramUsedBytes } = this._sampleGpu();

    return {
      cpuPercent,
      gpuPercent,
      gpuVramUsedBytes,
      ramPercent,
      ramUsedBytes,
      ramTotalBytes,
      netDownBytesPerSec,
      netUpBytesPerSec
    };
  }

  _sampleCpu() {
    const cpus = os.cpus() || [];
    let idle = 0;
    let total = 0;
    for (const c of cpus) {
      for (const k of Object.keys(c.times)) total += c.times[k];
      idle += c.times.idle;
    }
    let pct = 0;
    if (this._prevCpu) {
      const idleDelta = idle - this._prevCpu.idle;
      const totalDelta = total - this._prevCpu.total;
      if (totalDelta > 0) pct = Math.max(0, Math.min(100, (1 - idleDelta / totalDelta) * 100));
    }
    this._prevCpu = { idle, total };
    return pct;
  }

  _sampleRam() {
    let total = os.totalmem();
    let avail = os.freemem();
    if (IS_LINUX) {
      try {
        const raw = fs.readFileSync('/proc/meminfo', 'utf8');
        const mTot = raw.match(/^MemTotal:\s+(\d+)\s+kB/m);
        const mAvail = raw.match(/^MemAvailable:\s+(\d+)\s+kB/m);
        if (mTot) total = parseInt(mTot[1], 10) * 1024;
        if (mAvail) avail = parseInt(mAvail[1], 10) * 1024;
      } catch {}
    }
    const used = Math.max(0, total - avail);
    return {
      ramTotalBytes: total,
      ramUsedBytes: used,
      ramPercent: total > 0 ? Math.round((used / total) * 100) : 0
    };
  }

  _sampleNet() {
    let down = 0;
    let up = 0;
    const now = Date.now();
    if (IS_LINUX) {
      try {
        const raw = fs.readFileSync('/proc/net/dev', 'utf8');
        let rx = 0;
        let tx = 0;
        for (const line of raw.split('\n').slice(2)) {
          const parts = line.trim().split(/[:\s]+/);
          if (parts.length < 10 || parts[0] === 'lo') continue;
          rx += Number(parts[1]) || 0;
          tx += Number(parts[9]) || 0;
        }
        const sec = (now - this._prevTime) / 1000;
        if (this._prevNet && sec > 0.1) {
          down = Math.max(0, (rx - this._prevNet.rx) / sec);
          up = Math.max(0, (tx - this._prevNet.tx) / sec);
        }
        this._prevNet = { rx, tx };
      } catch {}
    }
    this._prevTime = now;
    return { netDownBytesPerSec: down, netUpBytesPerSec: up };
  }

  _sampleGpu() {
    let gpuPercent = 0;
    let gpuVramUsedBytes = 0;
    if (!IS_LINUX) return { gpuPercent, gpuVramUsedBytes };

    try {
      const nv = execFileSync('nvidia-smi', ['--query-gpu=utilization.gpu,memory.used', '--format=csv,noheader,nounits'], {
        encoding: 'utf8',
        timeout: 400,
        stdio: ['ignore', 'pipe', 'ignore']
      }).trim();
      if (nv) {
        const [u, m] = nv.split('\n')[0].split(',').map(s => parseFloat(s.trim()) || 0);
        return { gpuPercent: Math.max(0, Math.min(100, u)), gpuVramUsedBytes: m * 1024 * 1024 };
      }
    } catch {}

    // AMD / Intel sysfs fallback
    try {
      const cards = fs.readdirSync('/sys/class/drm').filter(d => /^card\d+$/.test(d));
      for (const c of cards) {
        const busy = parseFloat(fs.readFileSync(`/sys/class/drm/${c}/device/gpu_busy_percent`, 'utf8').trim());
        if (!isNaN(busy)) gpuPercent = Math.max(gpuPercent, busy);
        try {
          const vram = parseInt(fs.readFileSync(`/sys/class/drm/${c}/device/mem_info_vram_used`, 'utf8').trim(), 10);
          if (vram > gpuVramUsedBytes) gpuVramUsedBytes = vram;
        } catch {}
      }
    } catch {}

    return { gpuPercent, gpuVramUsedBytes };
  }
}

module.exports = { LiveTelemetrySampler };
