'use strict';

const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('hwApi', {
  collectHardware: () => ipcRenderer.invoke('hw:collect'),
  sampleTelemetry: () => ipcRenderer.invoke('hw:telemetry'),
  runBenchmark: () => ipcRenderer.invoke('hw:benchmark'),
  runPing: () => ipcRenderer.invoke('hw:ping'),
  loadSettings: () => ipcRenderer.invoke('hw:load-settings'),
  saveSettings: (settings) => ipcRenderer.invoke('hw:save-settings', settings),
  copyReport: (snapshot, privacyMode) => ipcRenderer.invoke('hw:copy-report', { snapshot, privacyMode }),
  exportReport: (snapshot, privacyMode, pngDataUrl) => ipcRenderer.invoke('hw:export-report', { snapshot, privacyMode, pngDataUrl }),
  openTrustedUrl: (url) => ipcRenderer.invoke('hw:open-trusted-url', url)
});
