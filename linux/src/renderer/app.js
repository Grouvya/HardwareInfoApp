'use strict';

const ACCENTS = {
  SkyBlue: '#60CDFF',
  AeroCyan: '#22D3EE',
  Emerald: '#34D399',
  Violet: '#A78BFA',
  Amber: '#FBBF24',
  Rose: '#FB7185'
};

const NAV_KEYS = ['Overview', 'CPU', 'GPU', 'Memory', 'Storage', 'Motherboard', 'Network', 'Peripherals', 'Processes', 'Health', 'Benchmark', 'OS'];

const state = {
  settings: { lang: 'en', privacyMode: true, glassStyle: 'Aero', glassOpacity: 62, accentKey: 'SkyBlue' },
  activeSection: 'Overview',
  search: '',
  snapshot: null,
  benchmark: null,
  benchRunning: false,
  pings: null,
  pingRunning: false,
  telemetry: { cpuPercent: 0, gpuPercent: 0, gpuVramUsedBytes: 0, ramPercent: 0, ramUsedBytes: 0, ramTotalBytes: 0, netDownBytesPerSec: 0, netUpBytesPerSec: 0 },
  hist: { cpu: [], gpu: [], ram: [], net: [] }
};

function t() { return window.I18N[state.settings.lang] || window.I18N.en; }
function redact(val) {
  if (!val || val === 'N/A' || val === 'None') return val || 'N/A';
  return state.settings.privacyMode ? t().redacted : val;
}
function fmtBytes(bytes) {
  const b = Number(bytes) || 0;
  if (b <= 0) return '0 B';
  const u = ['B', 'KB', 'MB', 'GB', 'TB'];
  let v = b; let i = 0;
  while (v >= 1024 && i < u.length - 1) { v /= 1024; i++; }
  return `${v.toFixed(v >= 100 ? 0 : 2)} ${u[i]}`;
}
function fmtRate(bps) {
  if (bps < 1024) return `${Math.round(bps)} B/s`;
  if (bps < 1024 * 1024) return `${(bps / 1024).toFixed(1)} KB/s`;
  return `${(bps / (1024 * 1024)).toFixed(2)} MB/s`;
}
function esc(s) {
  return String(s ?? 'N/A').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
}

function applyTheme() {
  const { glassStyle, glassOpacity, accentKey } = state.settings;
  document.body.className = `style-${glassStyle.toLowerCase()}`;
  document.documentElement.style.setProperty('--glass-alpha', (glassOpacity / 100).toFixed(2));
  document.documentElement.style.setProperty('--card-alpha', Math.min(0.95, (glassOpacity + 10) / 100).toFixed(2));
  document.documentElement.style.setProperty('--accent', ACCENTS[accentKey] || ACCENTS.SkyBlue);
  document.getElementById('val-opacity').textContent = `${glassOpacity}%`;
  document.getElementById('opacity-slider').value = String(glassOpacity);

  document.querySelectorAll('.accent-dot').forEach(el => {
    el.classList.toggle('active', el.dataset.key === accentKey);
  });
}

function applyChrome() {
  const L = t();
  document.getElementById('lbl-opacity').textContent = L.opacity;
  document.getElementById('lbl-accent').textContent = L.accent;
  document.getElementById('created-by').textContent = L.createdBy;
  document.getElementById('support-label').textContent = L.support;
  document.getElementById('btn-lang').textContent = L.langBtn;
  document.getElementById('btn-glass').textContent = state.settings.glassStyle === 'Aero' ? L.glassAero : (state.settings.glassStyle === 'Acrylic' ? L.glassAcrylic : L.glassSolid);
  document.getElementById('btn-privacy').textContent = state.settings.privacyMode ? L.privacyOn : L.privacyOff;
  document.getElementById('btn-export').textContent = L.exportBtn;
  document.getElementById('btn-copy').textContent = L.copyBtn;
  document.getElementById('btn-refresh').textContent = L.refreshBtn;
  document.getElementById('search-input').placeholder = L.searchPlaceholder;
  document.getElementById('machine-status').textContent = state.settings.privacyMode ? L.privacyActive : (state.snapshot?.os?.computerName || 'Linux');

  renderNav();
}

function renderNav() {
  const L = t();
  const host = document.getElementById('nav-list');
  host.innerHTML = NAV_KEYS.map(key => `
    <div class="nav-item ${state.activeSection === key ? 'active' : ''}" data-section="${key}">
      <span class="nav-dot"></span>
      <span>${esc(L.nav[key])}</span>
    </div>
  `).join('');
  host.querySelectorAll('.nav-item').forEach(el => {
    el.addEventListener('click', () => {
      state.activeSection = el.dataset.section;
      state.search = '';
      document.getElementById('search-input').value = '';
      renderNav();
      renderContent();
    });
  });
}

function sparkPoints(arr, maxVal) {
  if (!arr.length) return '';
  const w = 220; const h = 36;
  const step = arr.length > 1 ? w / (arr.length - 1) : w;
  return arr.map((v, i) => {
    const n = maxVal > 0 ? Math.max(0, Math.min(1, v / maxVal)) : 0;
    return `${(i * step).toFixed(1)},${(h - n * (h - 4) - 2).toFixed(1)}`;
  }).join(' ');
}

function updateLiveDom() {
  const s = state.telemetry;
  const setTxt = (id, v) => { const el = document.getElementById(id); if (el) el.textContent = v; };
  const setPts = (id, arr, max) => { const el = document.getElementById(id); if (el) el.setAttribute('points', sparkPoints(arr, max)); };

  setTxt('live-cpu-val', `${s.cpuPercent.toFixed(1)}%`);
  setTxt('live-gpu-val', `${s.gpuPercent.toFixed(1)}%`);
  setTxt('live-gpu-sub', s.gpuVramUsedBytes > 0 ? `VRAM: ${fmtBytes(s.gpuVramUsedBytes)}` : 'DRM / GPU');
  setTxt('live-ram-val', `${s.ramPercent}%`);
  setTxt('live-ram-sub', `${fmtBytes(s.ramUsedBytes)} / ${fmtBytes(s.ramTotalBytes)}`);
  setTxt('live-net-val', `↓ ${fmtRate(s.netDownBytesPerSec)}`);
  setTxt('live-net-sub', `↑ ${fmtRate(s.netUpBytesPerSec)}`);

  setPts('spark-cpu', state.hist.cpu, 100);
  setPts('spark-gpu', state.hist.gpu, 100);
  setPts('spark-ram', state.hist.ram, 100);
  setPts('spark-net', state.hist.net, Math.max(50, ...state.hist.net));
}

function rowHtml(k, v, mono = false) {
  return `<div class="spec-row"><div class="spec-key">${esc(k)}</div><div class="spec-val ${mono ? 'mono' : ''}">${esc(v)}</div></div>`;
}

function barHtml(title, detail, pct) {
  const c = Math.max(0, Math.min(100, pct || 0));
  const color = c >= 85 ? 'var(--red)' : (c >= 70 ? 'var(--amber)' : 'var(--accent)');
  return `<div class="bar-wrap"><div class="bar-head"><span>${esc(title)}</span><span style="color:var(--text-sec)">${esc(detail)}</span></div><div class="bar-track"><div class="bar-fill" style="width:${c}%;background:${color}"></div></div></div>`;
}

function renderContent() {
  const host = document.getElementById('content-host');
  const s = state.snapshot;
  const L = t();
  if (!s) { host.innerHTML = `<div class="card">${esc(L.scanning)}</div>`; return; }

  if (state.search) {
    document.getElementById('section-title').textContent = `Search — "${state.search}"`;
    document.getElementById('section-subtitle').textContent = 'Matching specifications across all categories';
    const q = state.search.toLowerCase();
    const pairs = [
      ['CPU • Model', s.cpu.name],
      ['CPU • Architecture', s.cpu.architecture],
      ['CPU • Virtualization', s.cpu.virtualization],
      ...s.gpus.map(g => ['GPU • ' + g.name, `VRAM: ${fmtBytes(g.vramBytes)} • ${g.driverVersion}`]),
      ['RAM • Total', `${fmtBytes(s.memory.totalBytes)} (${s.memory.usagePercent}% used)`],
      ...s.physicalDisks.map(d => ['Storage • ' + d.model, `${d.driveKind} • ${fmtBytes(d.sizeBytes)}`]),
      ['Motherboard', `${s.motherboard.boardManufacturer} ${s.motherboard.boardProduct}`],
      ['BIOS / UEFI', `${s.motherboard.biosVersion} • ${s.motherboard.firmwareType} • Secure Boot: ${s.motherboard.secureBoot}`],
      ['OS • Distro', `${s.os.caption} (Kernel ${s.os.kernel})`]
    ].filter(([k, v]) => k.toLowerCase().includes(q) || String(v).toLowerCase().includes(q));

    host.innerHTML = pairs.length
      ? `<div class="card"><div class="card-title">Matches (${pairs.length})</div>${pairs.map(([k, v]) => rowHtml(k, v)).join('')}</div>`
      : `<div class="card">${esc(L.noMatches)}</div>`;
    return;
  }

  const [title, sub] = L.titles[state.activeSection] || ['Hardware Info', ''];
  document.getElementById('section-title').textContent = title;
  document.getElementById('section-subtitle').textContent = sub;

  if (state.activeSection === 'Overview') {
    const gpu0 = s.gpus[0];
    const totalDisk = s.physicalDisks.reduce((a, d) => a + (d.sizeBytes || 0), 0);
    host.innerHTML = `
      <div class="card hero-card">
        <div class="hero-title">${esc(s.os.caption)}</div>
        <div class="hero-sub">Kernel ${esc(s.os.kernel)} • ${esc(s.os.architecture)} • ${esc(s.os.desktop)} (${esc(s.os.sessionType)}) • Uptime ${esc(s.os.uptime)}</div>
        <div class="pills">
          <span class="pill">${s.cpu.physicalCores}C / ${s.cpu.logicalProcessors}T</span>
          <span class="pill green">${fmtBytes(s.memory.totalBytes)} RAM</span>
          ${gpu0 && gpu0.vramBytes > 0 ? `<span class="pill purple">${fmtBytes(gpu0.vramBytes)} VRAM</span>` : ''}
          <span class="pill">${esc(s.motherboard.firmwareType)}</span>
          <span class="pill ${s.motherboard.secureBoot === 'Enabled' ? 'green' : 'amber'}">Secure Boot: ${esc(s.motherboard.secureBoot)}</span>
        </div>
      </div>

      <div class="grid-4">
        <div class="card spark-card">
          <div class="spark-label" style="color:var(--accent)">${esc(L.liveCpu)}</div>
          <div id="live-cpu-val" class="spark-val">0%</div>
          <div class="spark-sub">${s.cpu.physicalCores}C / ${s.cpu.logicalProcessors}T</div>
          <svg class="spark-svg" viewBox="0 0 220 36"><polyline id="spark-cpu" fill="none" stroke="var(--accent)" stroke-width="2.2"/></svg>
        </div>
        <div class="card spark-card">
          <div class="spark-label" style="color:var(--purple)">${esc(L.liveGpu)}</div>
          <div id="live-gpu-val" class="spark-val">0%</div>
          <div id="live-gpu-sub" class="spark-sub">DRM / GPU</div>
          <svg class="spark-svg" viewBox="0 0 220 36"><polyline id="spark-gpu" fill="none" stroke="var(--purple)" stroke-width="2.2"/></svg>
        </div>
        <div class="card spark-card">
          <div class="spark-label" style="color:var(--green)">${esc(L.liveRam)}</div>
          <div id="live-ram-val" class="spark-val">${s.memory.usagePercent}%</div>
          <div id="live-ram-sub" class="spark-sub">${fmtBytes(s.memory.usedBytes)} / ${fmtBytes(s.memory.totalBytes)}</div>
          <svg class="spark-svg" viewBox="0 0 220 36"><polyline id="spark-ram" fill="none" stroke="var(--green)" stroke-width="2.2"/></svg>
        </div>
        <div class="card spark-card">
          <div class="spark-label" style="color:var(--cyan)">${esc(L.liveNet)}</div>
          <div id="live-net-val" class="spark-val" style="font-size:18px">↓ 0 B/s</div>
          <div id="live-net-sub" class="spark-sub">↑ 0 B/s</div>
          <svg class="spark-svg" viewBox="0 0 220 36"><polyline id="spark-net" fill="none" stroke="var(--cyan)" stroke-width="2.2"/></svg>
        </div>
      </div>

      <div class="grid-2">
        <div class="card summary-card" data-jump="CPU"><div class="cat-tag" style="color:var(--accent)">PROCESSOR</div><div class="sum-main">${esc(s.cpu.name)}</div><div class="sum-sub">${s.cpu.physicalCores}C / ${s.cpu.logicalProcessors}T • ${esc(s.cpu.architecture)}</div></div>
        <div class="card summary-card" data-jump="GPU"><div class="cat-tag" style="color:var(--purple)">GRAPHICS</div><div class="sum-main">${esc(gpu0 ? gpu0.name : 'N/A')}</div><div class="sum-sub">${gpu0 ? `VRAM: ${fmtBytes(gpu0.vramBytes)} • ${esc(gpu0.driverVersion)}` : 'N/A'}</div></div>
        <div class="card summary-card" data-jump="Memory"><div class="cat-tag" style="color:var(--green)">MEMORY</div><div class="sum-main">${fmtBytes(s.memory.totalBytes)} RAM</div><div class="sum-sub">Used: ${fmtBytes(s.memory.usedBytes)} (${s.memory.usagePercent}%)</div></div>
        <div class="card summary-card" data-jump="Storage"><div class="cat-tag" style="color:var(--amber)">STORAGE</div><div class="sum-main">${s.physicalDisks.length} Drive(s) — ${fmtBytes(totalDisk)}</div><div class="sum-sub">${s.volumes.length} mounted volume(s)</div></div>
      </div>

      <div class="card">
        <div class="card-title">Memory &amp; Storage Utilization</div>
        ${barHtml('System Memory (RAM)', `${fmtBytes(s.memory.usedBytes)} / ${fmtBytes(s.memory.totalBytes)} (${s.memory.usagePercent}%)`, s.memory.usagePercent)}
        ${s.volumes.map(v => barHtml(`${v.mountPoint} [${v.fileSystem}]`, `${fmtBytes(v.usedBytes)} / ${fmtBytes(v.totalBytes)} (${v.usagePercent}%)`, v.usagePercent)).join('')}
      </div>
    `;
    host.querySelectorAll('.summary-card').forEach(el => {
      el.addEventListener('click', () => { state.activeSection = el.dataset.jump; renderNav(); renderContent(); });
    });
    updateLiveDom();
    return;
  }

  if (state.activeSection === 'CPU') {
    host.innerHTML = `<div class="card"><div class="card-title">${esc(s.cpu.name)}</div>
      ${rowHtml('Manufacturer', s.cpu.manufacturer)}
      ${rowHtml('Architecture', s.cpu.architecture)}
      ${rowHtml('Physical Cores', s.cpu.physicalCores)}
      ${rowHtml('Logical Threads', s.cpu.logicalProcessors)}
      ${rowHtml('Max Clock', s.cpu.maxClockMhz ? `${s.cpu.maxClockMhz} MHz` : 'N/A')}
      ${rowHtml('Cache Size', s.cpu.cacheSize)}
      ${rowHtml('Virtualization', s.cpu.virtualization)}
    </div>`;
  } else if (state.activeSection === 'GPU') {
    host.innerHTML = s.gpus.map((g, i) => `<div class="card"><div class="card-title">GPU #${i + 1} — ${esc(g.name)}</div>
      ${rowHtml('Dedicated VRAM', g.vramBytes > 0 ? fmtBytes(g.vramBytes) : 'Shared / N/A')}
      ${rowHtml('Driver', g.driverVersion, true)}
      ${rowHtml('Status', g.status)}
    </div>`).join('') || '<div class="card">No GPUs detected.</div>';
  } else if (state.activeSection === 'Memory') {
    host.innerHTML = `<div class="card"><div class="card-title">Memory Overview</div>
      ${barHtml('Physical RAM', `${fmtBytes(s.memory.usedBytes)} / ${fmtBytes(s.memory.totalBytes)} (${s.memory.usagePercent}%)`, s.memory.usagePercent)}
      ${rowHtml('Total RAM', fmtBytes(s.memory.totalBytes))}
      ${rowHtml('Available RAM', fmtBytes(s.memory.availableBytes))}
      ${rowHtml('Used RAM', fmtBytes(s.memory.usedBytes))}
    </div>`;
  } else if (state.activeSection === 'Storage') {
    host.innerHTML = `<div class="card"><div class="card-title">Mounted Volumes</div>
      ${s.volumes.length ? s.volumes.map(v => barHtml(`${v.mountPoint} (${v.device}) [${v.fileSystem}]`, `${fmtBytes(v.freeBytes)} free of ${fmtBytes(v.totalBytes)}`, v.usagePercent)).join('') : 'No mounted volumes.'}
    </div>` + s.physicalDisks.map((d, i) => `<div class="card"><div class="card-title">Disk #${i} — ${esc(d.model)}</div>
      ${rowHtml('Drive Type', d.driveKind)}
      ${rowHtml('Bus Type', d.busType)}
      ${rowHtml('Capacity', fmtBytes(d.sizeBytes))}
      ${rowHtml('Health Status', d.healthStatus)}
      ${rowHtml('Serial Number', redact(d.serialNumber), true)}
    </div>`).join('');
  } else if (state.activeSection === 'Motherboard') {
    const mb = s.motherboard;
    host.innerHTML = `<div class="card"><div class="card-title">Motherboard &amp; System</div>
      ${rowHtml('Board Manufacturer', mb.boardManufacturer)}
      ${rowHtml('Board Product', mb.boardProduct)}
      ${rowHtml('Board Version', mb.boardVersion)}
      ${rowHtml('Board Serial', redact(mb.boardSerial), true)}
      ${rowHtml('System Vendor / Model', `${mb.systemManufacturer} ${mb.systemModel}`)}
    </div><div class="card"><div class="card-title">BIOS / UEFI</div>
      ${rowHtml('BIOS Vendor', mb.biosManufacturer)}
      ${rowHtml('BIOS Version', mb.biosVersion, true)}
      ${rowHtml('BIOS Date', mb.biosReleaseDate)}
      ${rowHtml('Firmware Mode', mb.firmwareType)}
      ${rowHtml('Secure Boot', mb.secureBoot)}
    </div>`;
  } else if (state.activeSection === 'Network') {
    host.innerHTML = `<div class="card"><div class="card-title">DNS &amp; Network Latency Test</div>
      <button id="btn-run-ping" class="btn btn-primary" style="margin-bottom:12px" ${state.pingRunning ? 'disabled' : ''}>${esc(state.pingRunning ? L.runningPing : L.runPing)}</button>
      ${state.pings ? state.pings.map(p => rowHtml(`${p.label} (${p.host})`, p.success ? `${p.roundtripMs} ms` : 'Timeout', true)).join('') : ''}
    </div>` + s.networkAdapters.map(n => `<div class="card"><div class="card-title">${esc(n.name)} • ${esc(n.status)}</div>
      ${rowHtml('MAC Address', redact(n.macAddress), true)}
      ${rowHtml('IPv4', redact(n.ipv4), true)}
      ${rowHtml('IPv6', redact(n.ipv6), true)}
    </div>`).join('');
    document.getElementById('btn-run-ping')?.addEventListener('click', async () => {
      state.pingRunning = true; renderContent();
      state.pings = await window.hwApi.runPing();
      state.pingRunning = false; renderContent();
    });
  } else if (state.activeSection === 'Peripherals') {
    host.innerHTML = `<div class="card"><div class="card-title">Displays</div>${s.displays.length ? s.displays.map(d => rowHtml(d.name, `${d.resolution}${d.isPrimary ? ' (Primary)' : ''}`)).join('') : 'None detected.'}</div>
      <div class="card"><div class="card-title">Audio Sinks</div>${s.audioDevices.length ? s.audioDevices.map(a => rowHtml(a.name, a.status)).join('') : 'None detected.'}</div>
      <div class="card"><div class="card-title">USB Peripherals</div>${s.usbDevices.length ? s.usbDevices.map(u => rowHtml(u.category, u.name)).join('') : 'None detected.'}</div>`;
  } else if (state.activeSection === 'Processes') {
    host.innerHTML = `<div class="card"><div class="card-title">Top Processes (by RAM)</div>${s.topProcesses.length ? s.topProcesses.map(p => rowHtml(`${p.name} (PID ${p.pid})`, `${p.memoryMb.toFixed(1)} MB`, true)).join('') : 'None.'}</div>
      <div class="card"><div class="card-title">Autostart Applications</div>${s.startupApps.length ? s.startupApps.map(st => rowHtml(st.name, `[${st.scope}] ${redact(st.command)}`, true)).join('') : 'None.'}</div>`;
  } else if (state.activeSection === 'Health') {
    const h = s.health;
    host.innerHTML = `<div class="card"><div class="card-title">Linux Security &amp; Gaming Readiness</div>
      ${rowHtml('TPM Security Module', h.tpmStatus)}
      ${rowHtml('Secure Boot', h.secureBootStatus)}
      ${rowHtml('Firmware Mode', h.firmwareMode)}
      ${rowHtml('Display Session', h.sessionType)}
      ${rowHtml('Vulkan Support', h.vulkanStatus)}
      ${rowHtml('Feral GameMode', h.gameModeStatus)}
    </div>`;
  } else if (state.activeSection === 'Benchmark') {
    const b = state.benchmark;
    host.innerHTML = `<div class="card"><div class="card-title">${esc(L.titles.Benchmark[0])}</div>
      <button id="btn-run-bench" class="btn btn-primary" ${state.benchRunning ? 'disabled' : ''}>${esc(state.benchRunning ? L.runningBench : L.runBench)}</button>
    </div>` + (b ? `<div class="grid-3">
      <div class="card"><div class="cat-tag" style="color:var(--accent)">SINGLE-CORE</div><div class="spark-val">${b.singleCoreScore.toLocaleString()} pts</div><div class="sum-sub">1 Thread</div></div>
      <div class="card"><div class="cat-tag" style="color:var(--green)">MULTI-CORE</div><div class="spark-val">${b.multiCoreScore.toLocaleString()} pts</div><div class="sum-sub">${b.logicalCores} Threads</div></div>
      <div class="card"><div class="cat-tag" style="color:var(--purple)">MEMORY BANDWIDTH</div><div class="spark-val">${b.memoryBandwidthGbSec} GB/s</div><div class="sum-sub">32 MB Copy (${b.elapsedMs} ms)</div></div>
    </div>` : '');
    document.getElementById('btn-run-bench')?.addEventListener('click', async () => {
      state.benchRunning = true; renderContent();
      state.benchmark = await window.hwApi.runBenchmark();
      state.benchRunning = false; renderContent();
    });
  } else if (state.activeSection === 'OS') {
    host.innerHTML = `<div class="card"><div class="card-title">Linux Operating System</div>
      ${rowHtml('Distribution', s.os.caption)}
      ${rowHtml('Kernel', s.os.kernel, true)}
      ${rowHtml('Architecture', s.os.architecture)}
      ${rowHtml('Desktop Environment', `${s.os.desktop} (${s.os.sessionType})`)}
      ${rowHtml('Hostname', redact(s.os.computerName))}
      ${rowHtml('User', redact(s.os.userName))}
      ${rowHtml('Uptime', s.os.uptime)}
    </div><div class="card"><div class="card-title">Power &amp; Battery</div>
      ${rowHtml('Battery', s.battery.name)}
      ${rowHtml('Status', s.battery.status)}
      ${s.battery.hasBattery ? barHtml('Charge', `${s.battery.chargePercent}%`, s.battery.chargePercent) : ''}
    </div>`;
  }
}

function renderSpecCardPngDataUrl() {
  const s = state.snapshot;
  const c = document.createElement('canvas');
  c.width = 1200; c.height = 630;
  const ctx = c.getContext('2d');
  const g = ctx.createLinearGradient(0, 0, 1200, 630);
  g.addColorStop(0, '#0B1220'); g.addColorStop(1, '#16122A');
  ctx.fillStyle = g; ctx.fillRect(0, 0, 1200, 630);

  ctx.fillStyle = '#F8FAFC'; ctx.font = 'bold 34px sans-serif';
  ctx.fillText('Hardware Info — PC Specs (Linux)', 44, 68);
  ctx.fillStyle = '#60CDFF'; ctx.font = '16px sans-serif';
  ctx.fillText(`${s.os.caption} • Kernel ${s.os.kernel} • ${s.os.architecture}`, 46, 98);

  const cards = [
    ['PROCESSOR', s.cpu.name, `${s.cpu.physicalCores}C / ${s.cpu.logicalProcessors}T • ${s.cpu.architecture}`, '#60CDFF'],
    ['GRAPHICS', s.gpus[0]?.name || 'N/A', s.gpus[0] ? `VRAM: ${fmtBytes(s.gpus[0].vramBytes)} • ${s.gpus[0].driverVersion}` : 'N/A', '#A78BFA'],
    ['MEMORY', `${fmtBytes(s.memory.totalBytes)} RAM`, `Used: ${fmtBytes(s.memory.usedBytes)} (${s.memory.usagePercent}%)`, '#34D399'],
    ['STORAGE', `${s.physicalDisks.length} Drive(s)`, `${s.volumes.length} mounted volume(s)`, '#FBBF24'],
    ['MOTHERBOARD', `${s.motherboard.boardManufacturer} ${s.motherboard.boardProduct}`.trim(), `BIOS ${s.motherboard.biosVersion} • ${s.motherboard.firmwareType}`, '#22D3EE'],
    ['SECURITY & SESSION', `TPM: ${s.health.tpmStatus}`, `Session: ${s.os.sessionType} • Secure Boot: ${s.motherboard.secureBoot}`, '#60CDFF']
  ];

  cards.forEach(([cat, main, sub, col], idx) => {
    const x = idx % 2 === 0 ? 44 : 612;
    const y = 132 + Math.floor(idx / 2) * 150;
    ctx.fillStyle = 'rgba(24, 33, 50, 0.88)';
    ctx.strokeStyle = 'rgba(255,255,255,0.28)';
    ctx.lineWidth = 1.2;
    ctx.beginPath(); ctx.roundRect(x, y, 544, 132, 14); ctx.fill(); ctx.stroke();
    ctx.fillStyle = col; ctx.font = 'bold 13px sans-serif'; ctx.fillText(cat, x + 20, y + 30);
    ctx.fillStyle = '#F8FAFC'; ctx.font = 'bold 20px sans-serif'; ctx.fillText(String(main).slice(0, 44), x + 20, y + 66);
    ctx.fillStyle = '#94A3B8'; ctx.font = '14px sans-serif'; ctx.fillText(String(sub).slice(0, 64), x + 20, y + 100);
  });

  ctx.fillStyle = '#94A3B8'; ctx.font = '14px sans-serif';
  ctx.fillText(`Hardware Info — created with <3 by Grouvya! • ${state.settings.privacyMode ? 'Privacy Mode Protected' : 'Full Report'}`, 46, 602);
  return c.toDataURL('image/png');
}

async function refreshHardware() {
  document.getElementById('status-text').textContent = t().scanning;
  state.snapshot = await window.hwApi.collectHardware();
  document.getElementById('status-text').textContent = t().updatedAt + new Date().toTimeString().slice(0, 8);
  applyChrome();
  renderContent();
}

async function init() {
  state.settings = await window.hwApi.loadSettings();

  // Build accent dots
  const dotsHost = document.getElementById('accent-dots');
  dotsHost.innerHTML = Object.entries(ACCENTS).map(([k, hex]) =>
    `<div class="accent-dot" data-key="${k}" style="background:${hex}" title="${k}"></div>`
  ).join('');
  dotsHost.querySelectorAll('.accent-dot').forEach(el => {
    el.addEventListener('click', () => {
      state.settings.accentKey = el.dataset.key;
      window.hwApi.saveSettings(state.settings);
      applyTheme();
    });
  });

  document.getElementById('opacity-slider').addEventListener('input', (e) => {
    state.settings.glassOpacity = Number(e.target.value);
    window.hwApi.saveSettings(state.settings);
    applyTheme();
  });

  document.getElementById('btn-lang').addEventListener('click', () => {
    state.settings.lang = state.settings.lang === 'ka' ? 'en' : 'ka';
    window.hwApi.saveSettings(state.settings);
    applyChrome(); renderContent();
  });

  document.getElementById('btn-glass').addEventListener('click', () => {
    state.settings.glassStyle = state.settings.glassStyle === 'Aero' ? 'Acrylic' : (state.settings.glassStyle === 'Acrylic' ? 'Solid' : 'Aero');
    window.hwApi.saveSettings(state.settings);
    applyTheme(); applyChrome();
  });

  document.getElementById('btn-privacy').addEventListener('click', () => {
    state.settings.privacyMode = !state.settings.privacyMode;
    window.hwApi.saveSettings(state.settings);
    applyChrome(); renderContent();
  });

  document.getElementById('btn-copy').addEventListener('click', async () => {
    if (!state.snapshot) return;
    await window.hwApi.copyReport(state.snapshot, state.settings.privacyMode);
    const btn = document.getElementById('btn-copy');
    btn.textContent = t().copied;
    setTimeout(() => { btn.textContent = t().copyBtn; }, 1500);
  });

  document.getElementById('btn-export').addEventListener('click', async () => {
    if (!state.snapshot) return;
    const pngUrl = renderSpecCardPngDataUrl();
    const res = await window.hwApi.exportReport(state.snapshot, state.settings.privacyMode, pngUrl);
    if (res && res.saved) {
      const btn = document.getElementById('btn-export');
      btn.textContent = t().exported;
      setTimeout(() => { btn.textContent = t().exportBtn; }, 1600);
    }
  });

  document.getElementById('btn-refresh').addEventListener('click', refreshHardware);
  document.getElementById('donate-link').addEventListener('click', (e) => {
    e.preventDefault();
    window.hwApi.openTrustedUrl('https://www.revolut.me/grouvya');
  });
  document.getElementById('search-input').addEventListener('input', (e) => {
    state.search = e.target.value.trim();
    renderContent();
  });

  window.addEventListener('keydown', (e) => {
    if (e.key === 'F5') { e.preventDefault(); refreshHardware(); }
    if (e.ctrlKey && e.key.toLowerCase() === 'f') { e.preventDefault(); document.getElementById('search-input').focus(); }
    if (e.ctrlKey && e.key.toLowerCase() === 'p') { e.preventDefault(); document.getElementById('btn-privacy').click(); }
    if (e.ctrlKey && e.key.toLowerCase() === 'l') { e.preventDefault(); document.getElementById('btn-lang').click(); }
    if (e.ctrlKey && e.key.toLowerCase() === 'e') { e.preventDefault(); document.getElementById('btn-export').click(); }
  });

  applyTheme();
  applyChrome();
  await refreshHardware();

  setInterval(async () => {
    state.telemetry = await window.hwApi.sampleTelemetry();
    const push = (arr, v) => { arr.push(v); if (arr.length > 30) arr.shift(); };
    push(state.hist.cpu, state.telemetry.cpuPercent);
    push(state.hist.gpu, state.telemetry.gpuPercent);
    push(state.hist.ram, state.telemetry.ramPercent);
    push(state.hist.net, (state.telemetry.netDownBytesPerSec + state.telemetry.netUpBytesPerSec) / 1024);
    updateLiveDom();
  }, 1200);
}

init();
