'use strict';

const fs = require('fs');
const path = require('path');
const { app, BrowserWindow, ipcMain, dialog, clipboard, shell } = require('electron');
const collector = require('./collector');
const { LiveTelemetrySampler } = require('./telemetry');
const { runBenchmark } = require('./benchmark');
const exporter = require('./exporter');

const telemetry = new LiveTelemetrySampler();
let mainWindow = null;

function getSettingsPath() {
  return path.join(app.getPath('userData'), 'settings.json');
}

function loadSettings() {
  const defaults = {
    lang: (app.getLocale() || '').toLowerCase().startsWith('ka') ? 'ka' : 'en',
    privacyMode: true,
    glassStyle: 'Aero',
    glassOpacity: 62,
    accentKey: 'SkyBlue'
  };
  try {
    const raw = fs.readFileSync(getSettingsPath(), 'utf8');
    return { ...defaults, ...JSON.parse(raw) };
  } catch {
    return defaults;
  }
}

function saveSettings(next) {
  try {
    const dir = path.dirname(getSettingsPath());
    fs.mkdirSync(dir, { recursive: true });
    fs.writeFileSync(getSettingsPath(), JSON.stringify(next, null, 2), 'utf8');
  } catch {}
}

function createWindow() {
  mainWindow = new BrowserWindow({
    width: 1240,
    height: 790,
    minWidth: 960,
    minHeight: 600,
    title: 'Hardware Info — PC Specs (Linux)',
    icon: path.join(__dirname, '..', 'assets', 'icon.png'),
    transparent: true,
    backgroundColor: '#00000000',
    autoHideMenuBar: true,
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false,
      sandbox: true
    }
  });

  // Security: prevent unexpected navigation or popups
  mainWindow.webContents.on('will-navigate', (e) => e.preventDefault());
  mainWindow.webContents.setWindowOpenHandler(() => ({ action: 'deny' }));

  mainWindow.loadFile(path.join(__dirname, 'renderer', 'index.html'));
}

app.whenReady().then(() => {
  telemetry.sample(); // prime CPU/net baseline
  createWindow();

  app.on('activate', () => {
    if (BrowserWindow.getAllWindows().length === 0) createWindow();
  });
});

app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') app.quit();
});

// IPC Handlers
ipcMain.handle('hw:collect', () => collector.collectAll());
ipcMain.handle('hw:telemetry', () => telemetry.sample());
ipcMain.handle('hw:benchmark', () => runBenchmark());
ipcMain.handle('hw:ping', () => collector.runPingTests());
ipcMain.handle('hw:load-settings', () => loadSettings());
ipcMain.handle('hw:save-settings', (_ev, settings) => {
  saveSettings(settings);
  return true;
});

ipcMain.handle('hw:copy-report', (_ev, { snapshot, privacyMode }) => {
  const txt = exporter.buildTextSummary(snapshot, Boolean(privacyMode));
  clipboard.writeText(txt);
  return true;
});

ipcMain.handle('hw:export-report', async (_ev, { snapshot, privacyMode, pngDataUrl }) => {
  const stamp = new Date().toISOString().slice(0, 16).replace(/[:T]/g, '-');
  const { canceled, filePath } = await dialog.showSaveDialog(mainWindow, {
    title: 'Export Hardware Report',
    defaultPath: `HardwareInfo_Specs_${stamp}.png`,
    filters: [
      { name: 'PNG Spec Card', extensions: ['png'] },
      { name: 'HTML Report', extensions: ['html'] },
      { name: 'JSON Report', extensions: ['json'] },
      { name: 'Text Report', extensions: ['txt'] }
    ]
  });
  if (canceled || !filePath) return { saved: false };

  const ext = path.extname(filePath).toLowerCase();
  if (ext === '.png' && typeof pngDataUrl === 'string' && pngDataUrl.startsWith('data:image/png;base64,')) {
    const buf = Buffer.from(pngDataUrl.replace(/^data:image\/png;base64,/, ''), 'base64');
    fs.writeFileSync(filePath, buf);
  } else if (ext === '.json') {
    fs.writeFileSync(filePath, exporter.buildJsonReport(snapshot, Boolean(privacyMode)), 'utf8');
  } else if (ext === '.html' || ext === '.htm') {
    fs.writeFileSync(filePath, exporter.buildHtmlReport(snapshot, Boolean(privacyMode)), 'utf8');
  } else {
    fs.writeFileSync(filePath, exporter.buildTextSummary(snapshot, Boolean(privacyMode)), 'utf8');
  }
  return { saved: true, filePath };
});

ipcMain.handle('hw:open-trusted-url', (_ev, url) => {
  try {
    const parsed = new URL(url);
    if (parsed.protocol !== 'https:') return false;
    if (parsed.hostname.toLowerCase() !== 'www.revolut.me') return false;
    shell.openExternal(parsed.toString());
    return true;
  } catch {
    return false;
  }
});
