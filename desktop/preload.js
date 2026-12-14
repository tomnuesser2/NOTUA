// Brücke zwischen notua.site und der Desktop-App.
// - window.notuaDesktop: index.html kann erkennen, dass es in der App läuft (zusätzlich zum UA-Marker).
// - Meldet die aktuellen UI-Farben an die App, damit das Startbild beim nächsten Start
//   im selben Look erscheint (hell, dunkel oder eigene Palette).
'use strict';
const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('notuaDesktop', {
  isDesktop: true,
  platform: process.platform,
  retry: () => ipcRenderer.send('notua:retry'),
  openInBrowser: () => ipcRenderer.send('notua:open-in-browser'),
  showLog: () => ipcRenderer.send('notua:show-log'),
  // Eigener Fensterrahmen (nur Windows): die Seite zeichnet die Knöpfe selbst
  customFrame: process.platform === 'win32',
  winMinimizeToTray: () => ipcRenderer.send('notua:win-minimize-to-tray'),
  winToggleMaximize: () => ipcRenderer.send('notua:win-toggle-maximize'),
  winClose: () => ipcRenderer.send('notua:win-close'),
  winState: () => ipcRenderer.invoke('notua:win-state'),
  // Boards-Ordner (Pfad kommt aus der Installation)
  dataDir: () => ipcRenderer.invoke('notua:data-dir'),
  dataWrite: (rel, data) => ipcRenderer.invoke('notua:data-write', rel, data),
  dataRead: (rel, enc) => ipcRenderer.invoke('notua:data-read', rel, enc),
  dataList: (rel) => ipcRenderer.invoke('notua:data-list', rel),
  dataRemove: (rel) => ipcRenderer.invoke('notua:data-remove', rel),
  dataOpen: () => ipcRenderer.send('notua:data-open'),
  onWinState: (cb) => { try { ipcRenderer.on('notua:win-state', (e, st) => cb(st)); } catch (err) {} }
});

const VARS = ['--canvas', '--canvas-dot', '--surface', '--surface-2', '--ink', '--muted', '--faint', '--border', '--accent', '--accent-ink', '--shadow', '--shadow-lg', '--tag-yellow', '--tag-blue', '--tag-pink', '--tag-alpha'];
let last = '';
function report() {
  try {
    if (location.protocol === 'file:') return;
    const root = document.documentElement;
    const cs = getComputedStyle(root);
    const vars = {};
    VARS.forEach(k => { const v = cs.getPropertyValue(k).trim(); if (v) vars[k] = v; });
    if (!vars['--surface']) return;
    const attr = root.getAttribute('data-theme');
    const dark = attr ? attr === 'dark' : matchMedia('(prefers-color-scheme: dark)').matches;
    const json = JSON.stringify({ dark, vars });
    if (json !== last) { last = json; ipcRenderer.send('notua:theme', { dark, vars }); }
  } catch (e) {}
}
let t = 0;
function soon() { clearTimeout(t); t = setTimeout(report, 400); }
window.addEventListener('DOMContentLoaded', () => {
  soon();
  try {
    new MutationObserver(soon).observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme', 'style', 'class'] });
    matchMedia('(prefers-color-scheme: dark)').addEventListener('change', soon);
  } catch (e) {}
});
window.addEventListener('beforeunload', report);
